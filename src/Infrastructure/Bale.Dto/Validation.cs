using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Bale.Client;

public sealed class ValidationException(string message) : Exception(message);

public static partial class Validation
{
    public static void Check(bool condition, string message)
    {
        if (!condition)
            throw new ValidationException(message);
    }

    public static Dictionary<string, long> Bot(Operation operation, JsonObject request,
        IReadOnlyDictionary<string, string> files, bool business)
    {
        Check(!operation.Blocked, "Official documentation omits the InputSticker wire schema.");
        var limits = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var field in operation.Fields.Where(f => f.Type == "InputFile"))
        {
            if (files.ContainsKey(field.Name))
            {
                Check(request[field.Name] is null, "Provide one source per file field.");
                request[field.Name] = "attach://" + field.Name;
            }
        }

        Object(request, operation.Fields);
        if (business || operation.Method.EndsWith("ForumTopic", StringComparison.Ordinal))
        {
            if (request["chat_id"] is JsonNode chat)
                Check(long.TryParse(chat.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                    out var privateId) && privateId > 0, "A positive numeric private chat ID is required.");
        }

        ValidateAttachments(operation, request, files, business, limits);
        ValidateOperation(operation.Method, request);
        return limits;
    }

    private static void ValidateAttachments(Operation operation, JsonObject request,
        IReadOnlyDictionary<string, string> files, bool business, Dictionary<string, long> limits)
    {
        foreach (var field in operation.Fields.Where(f => f.Type == "InputFile"))
        {
            var value = request[field.Name]?.GetValue<string>() ?? "";
            var multipartOnly = operation.Method is "setChatPhoto" or "uploadStickerFile";
            var part = FileSource(value, field.Name, files, limits, business, multipartOnly);
            if (part is not null && operation.Method == "uploadStickerFile")
                Extension(files[part], ".webp", ".png", ".tgs", ".webm");
            if (part is not null && operation.Method == "sendAudio")
                Extension(files[part], ".mp3", ".m4a");
            if (part is not null && operation.Method == "sendVideo")
                Extension(files[part], ".mp4");
        }

        if (request["media"] is JsonArray album)
        {
            Check(album.Count > 0, "The album cannot be empty.");
            foreach (var item in album.Cast<JsonObject>())
            {
                var mediaType = item["type"]!.GetValue<string>();
                var part = FileSource(item["media"]!.GetValue<string>(), mediaType, files, limits, false, false);
                if (item["thumbnail"] is JsonNode thumbnail)
                {
                    Check(part is not null, "A thumbnail requires an uploaded video.");
                    var thumbnailPart = FileSource(thumbnail.GetValue<string>(), "thumbnail", files, limits, false, true)!;
                    Extension(files[thumbnailPart], ".jpeg", ".jpg");
                }
            }
        }
        Check(limits.Count == files.Count, "Every attachment must match a documented file field.");
    }

    private static void ValidateOperation(string method, JsonObject request)
    {
        if (request["caption"] is JsonNode caption)
            Length(caption, 0, 4096);
        if (request["text"] is JsonNode messageText)
            Length(messageText, method == "answerCallbackQuery" ? 0 : 1,
                method == "answerCallbackQuery" ? 200 : 4096);
        if (method == "setWebhook" && request["url"]!.GetValue<string>() is { Length: > 0 } url)
            Check(Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
                uri.Port is 443 or 88 && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0,
                "Webhook URL must use HTTPS on port 443 or 88.");
        if (method == "sendChatAction")
            Check(request["action"]!.GetValue<string>() is "typing" or "upload_photo" or "record_video" or
                "upload_video" or "record_voice" or "upload_voice" or "choose_sticker", "Unsupported chat action.");
        if (method == "getUpdates")
        {
            Range(request["limit"], 1, 100);
            Range(request["timeout"], 0, long.MaxValue);
        }
        if (method == "sendLocation")
        {
            Range(request["latitude"], -90, 90);
            Range(request["longitude"], -180, 180);
            Range(request["horizontal_accuracy"], 0, 1500);
        }
        if (method is "createForumTopic" or "editForumTopic" && request["name"] is JsonNode name)
            Length(name, method == "createForumTopic" ? 1 : 0, 64);
        if (method is "sendInvoice" or "createInvoiceLink")
        {
            Length(request["title"]!, 1, 32);
            Length(request["description"]!, 1, 255);
            Check(Encoding.UTF8.GetByteCount(request["payload"]!.GetValue<string>()) is >= 1 and <= 128,
                "Invoice payload must be 1–128 UTF-8 bytes.");
            _ = Amount(request["prices"]!);
        }
        if (method == "answerPreCheckoutQuery" && request["ok"]!.GetValue<bool>() == false)
            Check(!string.IsNullOrWhiteSpace(request["error_message"]?.GetValue<string>()), "Rejection requires error_message.");
    }

    public static long Amount(JsonNode prices)
    {
        long amount = 0;
        try
        {
            foreach (var price in prices.AsArray())
            {
                var part = price!["amount"]!.GetValue<long>();
                Check(part > 0, "Each price must be positive.");
                amount = checked(amount + part);
            }
        }
        catch (OverflowException)
        {
            throw new ValidationException("Total price exceeds the supported integer range.");
        }
        Check(amount > 0, "At least one price is required.");
        return amount;
    }

    public static void Object(JsonNode? value, Field[] fields)
    {
        Check(value is JsonObject, "Expected a JSON object.");
        var obj = value!.AsObject();
        foreach (var entry in obj)
            Check(fields.Any(f => f.Name == entry.Key), "Request contains an unsupported field.");
        foreach (var field in fields)
        {
            var member = obj[field.Name];
            Check(member is not null || !field.Required, $"Missing {field.Name}.");
            if (member is not null)
                Value(member, field.Type);
        }
    }

    public static void Value(JsonNode value, string type)
    {
        var kind = value.GetValueKind();
        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            Check(value is JsonArray, "Expected a JSON array.");
            foreach (var item in value.AsArray())
            {
                Check(item is not null, "Null array entry.");
                Value(item!, type[..^2]);
            }
            return;
        }
        if (type.StartsWith("Safir", StringComparison.Ordinal))
        {
            SafirRequest.Validate(type, value);
            return;
        }

        switch (type)
        {
            case "string":
            case "InputFile":
                Check(kind == JsonValueKind.String, "Expected a string.");
                return;
            case "long":
                Check(kind == JsonValueKind.Number && value.AsValue().TryGetValue<long>(out _), "Expected a 64-bit integer.");
                return;
            case "bool":
                Check(kind is JsonValueKind.True or JsonValueKind.False, "Expected a Boolean.");
                return;
            case "double":
                Check(kind == JsonValueKind.Number && value.AsValue().TryGetValue<double>(out var number) &&
                    double.IsFinite(number), "Expected a finite number.");
                return;
            case "ChatId":
            case "StringOrInteger":
                Value(value, kind == JsonValueKind.String ? "string" : "long");
                if (kind == JsonValueKind.String)
                    Check(!string.IsNullOrWhiteSpace(value.GetValue<string>()), "Identifier cannot be empty.");
                return;
            case "Empty":
                Object(value, []);
                return;
            case "Markup":
                Check(value is JsonObject, "Keyboard markup must be an object.");
                Value(value, value["inline_keyboard"] is not null ? "InlineKeyboardMarkup" :
                    value["keyboard"] is not null ? "ReplyKeyboardMarkup" : "ReplyKeyboardRemove");
                return;
            case "InputMedia":
                Check(value is JsonObject && value["type"] is not null, "Album item requires type.");
                Value(value["type"]!, "string");
                Value(value, value["type"]!.GetValue<string>() switch
                {
                    "photo" => "InputMediaPhoto",
                    "video" => "InputMediaVideo",
                    _ => throw new ValidationException("Bale albums accept photo and video items.")
                });
                if (value["caption"] is JsonNode caption)
                    Length(caption, 0, 1024);
                return;
            case "KeyboardButton" when kind == JsonValueKind.String:
                Check(value.GetValue<string>().Length > 0, "Button text cannot be empty.");
                return;
        }

        ValidateModel(value, type);
    }

    private static void ValidateModel(JsonNode value, string type)
    {
        Object(value, Catalog.Models[type]);
        switch (type)
        {
            case "KeyboardButton":
            case "InlineKeyboardButton":
                Check(value["text"]!.GetValue<string>().Length > 0, "Button text cannot be empty.");
                if (value["style"] is JsonNode style)
                    Check(style.GetValue<string>() is "primary" or "success" or "danger", "Unsupported button style.");
                if (type == "InlineKeyboardButton")
                {
                    var actions = new[] { "url", "callback_data", "web_app", "copy_text", "disabled" };
                    Check(actions.Count(key => value[key] is not null) == 1, "An inline button needs one action or disabled.");
                    if (value["callback_data"] is JsonNode callback)
                        Check(Encoding.UTF8.GetByteCount(callback.GetValue<string>()) is >= 1 and <= 64,
                            "Callback data must be 1–64 UTF-8 bytes.");
                }
                else
                {
                    var actions = new[] { "request_contact", "request_location" };
                    Check(actions.Count(key => value[key]?.GetValue<bool>() == true) +
                        (value["web_app"] is null ? 0 : 1) <= 1, "A reply button accepts at most one action.");
                }
                break;
            case "WebAppInfo":
                Check(Uri.TryCreate(value["url"]!.GetValue<string>(), UriKind.Absolute, out var url) &&
                    url.Scheme == "https" && url.UserInfo.Length == 0, "Mini App URL must use HTTPS.");
                break;
            case "CopyTextButton":
                Length(value["text"]!, 1, 256);
                break;
            case "ReplyKeyboardRemove":
                Check(value["remove_keyboard"]!.GetValue<bool>(), "remove_keyboard must be true.");
                break;
            case "BotCommand":
                Check(CommandName().IsMatch(value["command"]!.GetValue<string>()), "Invalid command name.");
                Length(value["description"]!, 1, 256);
                break;
        }
    }

    private static string? FileSource(string value, string field, IReadOnlyDictionary<string, string> files,
        Dictionary<string, long> limits, bool business, bool multipartOnly)
    {
        Check(value.Length > 0 && !value.Any(char.IsWhiteSpace), "Invalid file source.");
        if (value.StartsWith("attach://", StringComparison.Ordinal))
        {
            var part = value[9..];
            Check(!business && PartName().IsMatch(part) && files.ContainsKey(part), "Invalid or missing multipart attachment.");
            var limit = field switch { "photo" => 10_000_000L, "thumbnail" => 199_999L, _ => 50_000_000L };
            if (limits.TryGetValue(part, out var prior))
                limit = Math.Min(limit, prior);
            limits[part] = limit;
            return part;
        }
        Check(!multipartOnly, "This file requires a multipart attachment.");
        if (value.Contains("://", StringComparison.Ordinal))
            Check(!business && Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0, "Unsupported remote file URL.");
        return null;
    }

    private static void Extension(string path, params string[] allowed) =>
        Check(allowed.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase), "Unsupported upload extension.");

    private static void Length(JsonNode value, int min, int max)
    {
        var length = value.GetValue<string>().EnumerateRunes().Count();
        Check(length >= min && length <= max, $"Expected text length between {min} and {max}.");
    }

    private static void Range(JsonNode? node, double min, double max)
    {
        if (node is null)
            return;
        var number = double.Parse(node.ToJsonString(), CultureInfo.InvariantCulture);
        Check(number >= min && number <= max, "Numeric value is outside the supported range.");
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_]{2,32}\z")]
    private static partial Regex CommandName();

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9_]{0,62}\z")]
    private static partial Regex PartName();
}
