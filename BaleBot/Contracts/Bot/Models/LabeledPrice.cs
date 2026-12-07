using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record LabeledPrice : WireModel
{
    [JsonPropertyName("label")]
    public required string Label { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }
}
