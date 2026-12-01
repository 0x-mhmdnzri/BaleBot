using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SetWebhookRequest
{
    [JsonPropertyName("url")]
    public required string Url { get; init; }
}
