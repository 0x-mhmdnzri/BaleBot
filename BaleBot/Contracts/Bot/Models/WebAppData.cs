using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record WebAppData : WireModel
{
    [JsonPropertyName("data")]
    public required string Data { get; init; }
}
