using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SafirSendRequest
{
    [JsonPropertyName("request_id")] public required string RequestId { get; init; }
    [JsonPropertyName("bot_id")] public required long BotId { get; init; }
    [JsonPropertyName("phone_number")] public required string PhoneNumber { get; init; }
    [JsonPropertyName("message_data")] public required SafirMessageData MessageData { get; init; }
}

public sealed record SafirMessageData
{
    [JsonPropertyName("message")] public SafirMessage? Message { get; init; }
    [JsonPropertyName("otp_message")] public SafirOtp? Otp { get; init; }
    [JsonPropertyName("template_message")] public SafirTemplate? Template { get; init; }
    [JsonPropertyName("is_secure")] public bool? IsSecure { get; init; }
}

public sealed record SafirMessage
{
    [JsonPropertyName("text")] public string? Text { get; init; }
    [JsonPropertyName("file_id")] public string? FileId { get; init; }
    [JsonPropertyName("copy_text")] public string? CopyText { get; init; }
    [JsonPropertyName("reply_markup")] public SafirMarkup? ReplyMarkup { get; init; }
}

public sealed record SafirOtp([property: JsonPropertyName("otp")] string Otp);

public sealed record SafirTemplate(
    [property: JsonPropertyName("template_id")] string TemplateId,
    [property: JsonPropertyName("text_fields")] IReadOnlyDictionary<string, string> TextFields);

public sealed record SafirMarkup([property: JsonPropertyName("inline_keyboard")] SafirButton[][] InlineKeyboard);

public sealed record SafirButton
{
    [JsonPropertyName("text")] public required string Text { get; init; }
    [JsonPropertyName("url")] public string? Url { get; init; }
    [JsonPropertyName("web_app")] public WebAppInfo? WebApp { get; init; }
    [JsonPropertyName("copy_text")] public string? CopyText { get; init; }
}

public interface ISafirLedger
{
    string? Reserve(string requestId, string digest);
    void Complete(string requestId, string messageId);
}
