using System.Text;
using System.Text.Json.Nodes;

namespace Bale.Client;

public static class SafirRequest
{
    public static string NormalizePhone(string phone)
    {
        var digits = new StringBuilder(phone.Length);
        foreach (var character in phone)
        {
            var value = character switch
            {
                >= '۰' and <= '۹' => (char)('0' + character - '۰'),
                >= '٠' and <= '٩' => (char)('0' + character - '٠'),
                _ => character
            };
            digits.Append(value);
        }
        var canonical = digits.ToString();
        if (canonical.StartsWith('+'))
            canonical = canonical[1..];
        else if (canonical.Length == 11 && canonical.StartsWith("09", StringComparison.Ordinal))
            canonical = "98" + canonical[1..];
        Validation.Check(canonical.Length == 12 && canonical.StartsWith("98", StringComparison.Ordinal) &&
            canonical.All(char.IsAsciiDigit), "Safir requires country code 98 and ten digits.");
        return canonical;
    }

    public static JsonObject Prepare(JsonObject source)
    {
        var request = (JsonObject)source.DeepClone();
        Validation.Object(request, [new("request_id", "string", true), new("bot_id", "long", true),
            new("phone_number", "string", true), new("message_data", "SafirMessageData", true)]);
        Validation.Check(request["request_id"]!.GetValue<string>().Length is > 0 and <= 200,
            "A stable request_id is required (local maximum 200 characters).");
        Validation.Check(request["bot_id"]!.GetValue<long>() > 0, "Safir bot ID must be positive.");
        request["phone_number"] = NormalizePhone(request["phone_number"]!.GetValue<string>());
        return request;
    }

    internal static readonly Dictionary<string, Field[]> Models = new(StringComparer.Ordinal)
    {
        ["SafirMessageData"] = [new("message", "SafirMessage", false), new("otp_message", "SafirOtp", false),
            new("template_message", "SafirTemplate", false), new("is_secure", "bool", false)],
        ["SafirMessage"] = [new("text", "string", false), new("file_id", "string", false),
            new("copy_text", "string", false), new("reply_markup", "SafirMarkup", false)],
        ["SafirOtp"] = [new("otp", "string", true)],
        ["SafirTemplate"] = [new("template_id", "string", true), new("text_fields", "SafirTextFields", true)],
        ["SafirMarkup"] = [new("inline_keyboard", "SafirButton[][]", true)],
        ["SafirButton"] = [new("text", "string", true), new("url", "string", false),
            new("web_app", "WebAppInfo", false), new("copy_text", "string", false)]
    };

    internal static void Validate(string model, JsonNode value)
    {
        if (model == "SafirTextFields")
        {
            Validation.Check(value is JsonObject, "Template fields must be an object.");
            foreach (var field in value.AsObject())
            {
                Validation.Check(field.Value is not null, "Template fields must be strings.");
                Validation.Value(field.Value!, "string");
            }
            return;
        }
        Validation.Object(value, Models[model]);
        switch (model)
        {
            case "SafirMessageData":
                Validation.Check(new[] { "message", "otp_message", "template_message" }.Count(key => value[key] is not null) == 1,
                    "Select exactly one Safir message variant.");
                break;
            case "SafirMessage":
                Validation.Check(value["text"] is not null || value["file_id"] is not null, "Message requires text or a file ID.");
                if (value["file_id"] is JsonNode file)
                    Validation.Check(!file.GetValue<string>().Contains("://", StringComparison.Ordinal), "Safir media requires a file ID.");
                break;
            case "SafirOtp":
                var otp = value["otp"]!.GetValue<string>();
                Validation.Check(otp.Length > 0 && otp.All(char.IsAsciiDigit), "OTP must be a numeric string.");
                break;
            case "SafirButton":
                Validation.Check(new[] { "url", "web_app", "copy_text" }.Any(key => value[key] is not null),
                    "Safir inline button requires at least one action.");
                break;
        }
    }
}
