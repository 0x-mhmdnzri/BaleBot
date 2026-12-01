using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ResponseParameters : WireModel
{
    [JsonPropertyName("retry_after")]
    public long? RetryAfter { get; init; }
}
