using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

[JsonConverter(typeof(StringOrIntegerConverter))]
public readonly record struct StringOrInteger
{
    public StringOrInteger(long number) => Number = number;
    public StringOrInteger(string text) => Text = text ?? throw new ArgumentNullException(nameof(text));
    public long? Number { get; }
    public string? Text { get; }
    public static implicit operator StringOrInteger(long value) => new(value);
    public static implicit operator StringOrInteger(string value) => new(value);
}

public sealed class StringOrIntegerConverter : JsonConverter<StringOrInteger>
{
    public override StringOrInteger Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.String => new(reader.GetString()!),
            JsonTokenType.Number when reader.TryGetInt64(out var number) => new(number),
            _ => throw new JsonException("Invalid string or integer.")
        };

    public override void Write(Utf8JsonWriter writer, StringOrInteger value, JsonSerializerOptions options)
    {
        if (value.Text is string text)
            writer.WriteStringValue(text);
        else if (value.Number is long number)
            writer.WriteNumberValue(number);
        else
            throw new JsonException("String or integer is uninitialized.");
    }
}

[JsonConverter(typeof(ChatMemberConverter))]
public record ChatMember : WireModel
{
    [JsonPropertyName("status")] public required string Status { get; init; }
    [JsonPropertyName("user")] public required User User { get; init; }
}

public sealed class ChatMemberConverter : JsonConverter<ChatMember>
{
    public override ChatMember Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("status", out var status) ||
            status.ValueKind != JsonValueKind.String)
            throw new JsonException("Chat member status is required.");
        return status.GetString() switch
        {
            "creator" => root.Deserialize<ChatMemberOwner>(options)!,
            "administrator" => root.Deserialize<ChatMemberAdministrator>(options)!,
            "member" => root.Deserialize<ChatMemberMember>(options)!,
            "restricted" => root.Deserialize<ChatMemberRestricted>(options)!,
            _ => root.Deserialize<UnknownChatMember>(options)!
        };
    }

    public override void Write(Utf8JsonWriter writer, ChatMember value, JsonSerializerOptions options)
    {
        if (value.GetType() == typeof(ChatMember))
            throw new JsonException("Select a ChatMember variant.");
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
    }

    private sealed record UnknownChatMember : ChatMember;
}

[JsonConverter(typeof(AlbumMediaConverter))]
public abstract record InputMedia : WireModel;

public sealed class AlbumMediaConverter : JsonConverter<InputMedia>
{
    public override InputMedia Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var kind) ||
            kind.ValueKind != JsonValueKind.String)
            throw new JsonException("Media discriminator is required.");
        return kind.GetString() switch
        {
            "photo" => root.Deserialize<InputMediaPhoto>(options)!,
            "video" => root.Deserialize<InputMediaVideo>(options)!,
            "animation" => root.Deserialize<InputMediaAnimation>(options)!,
            "audio" => root.Deserialize<InputMediaAudio>(options)!,
            "document" => root.Deserialize<InputMediaDocument>(options)!,
            _ => throw new JsonException("Unknown outgoing media type.")
        };
    }

    public override void Write(Utf8JsonWriter writer, InputMedia value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
}

[JsonConverter(typeof(KeyboardMarkupConverter))]
public abstract record KeyboardMarkup : WireModel;

public sealed class KeyboardMarkupConverter : JsonConverter<KeyboardMarkup>
{
    public override KeyboardMarkup Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Expected a keyboard object.");
        if (root.TryGetProperty("inline_keyboard", out _))
            return root.Deserialize<InlineKeyboardMarkup>(options)!;
        if (root.TryGetProperty("keyboard", out _))
            return root.Deserialize<ReplyKeyboardMarkup>(options)!;
        if (root.TryGetProperty("remove_keyboard", out _))
            return root.Deserialize<ReplyKeyboardRemove>(options)!;
        return root.Deserialize<UnknownKeyboardMarkup>(options)!;
    }

    public override void Write(Utf8JsonWriter writer, KeyboardMarkup value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);

    private sealed record UnknownKeyboardMarkup : KeyboardMarkup;
}

[JsonConverter(typeof(ReplyButtonConverter))]
public readonly record struct ReplyButton
{
    public ReplyButton(string text) => Text = text;
    public ReplyButton(KeyboardButton button) => Button = button;
    public string? Text { get; }
    public KeyboardButton? Button { get; }
    public static implicit operator ReplyButton(string value) => new(value);
    public static implicit operator ReplyButton(KeyboardButton value) => new(value);
}

public sealed class ReplyButtonConverter : JsonConverter<ReplyButton>
{
    public override ReplyButton Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String
            ? new(reader.GetString()!)
            : new(JsonSerializer.Deserialize<KeyboardButton>(ref reader, options) ?? throw new JsonException("Invalid reply button."));

    public override void Write(Utf8JsonWriter writer, ReplyButton value, JsonSerializerOptions options)
    {
        if (value.Text is string text)
            writer.WriteStringValue(text);
        else if (value.Button is KeyboardButton button)
            JsonSerializer.Serialize(writer, button, options);
        else
            throw new JsonException("Reply button is uninitialized.");
    }
}
