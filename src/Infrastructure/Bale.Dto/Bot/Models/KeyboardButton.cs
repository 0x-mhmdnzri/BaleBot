using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record KeyboardButton : WireModel
{
    [JsonPropertyName("text")]
    public required string Text { get; init; }

    [JsonPropertyName("request_contact")]
    public bool? RequestContact { get; init; }

    [JsonPropertyName("request_location")]
    public bool? RequestLocation { get; init; }

    [JsonPropertyName("web_app")]
    public WebAppInfo? WebApp { get; init; }

    [JsonPropertyName("style")]
    public string? Style { get; init; }
}
