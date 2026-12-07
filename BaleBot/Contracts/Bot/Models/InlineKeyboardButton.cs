using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record InlineKeyboardButton : WireModel
{
    [JsonPropertyName("text")]
    public required string Text { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("callback_data")]
    public string? CallbackData { get; init; }

    [JsonPropertyName("web_app")]
    public WebAppInfo? WebApp { get; init; }

    [JsonPropertyName("copy_text")]
    public CopyTextButton? CopyText { get; init; }

    [JsonPropertyName("style")]
    public string? Style { get; init; }

    [JsonPropertyName("disabled")]
    public JsonElement? Disabled { get; init; }
}
