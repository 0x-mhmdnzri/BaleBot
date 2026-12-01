using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Invoice : WireModel
{
    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("total_amount")]
    public required long TotalAmount { get; init; }
}
