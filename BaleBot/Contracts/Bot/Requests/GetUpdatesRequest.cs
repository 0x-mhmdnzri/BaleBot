using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record GetUpdatesRequest
{
    [JsonPropertyName("offset")]
    public long? Offset { get; init; }

    [JsonPropertyName("limit")]
    public long? Limit { get; init; }

    [JsonPropertyName("timeout")]
    public long? Timeout { get; init; }
}
