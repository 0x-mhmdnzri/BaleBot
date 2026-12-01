using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Transaction : WireModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("status")]
    public required string Status { get; init; }

    [JsonPropertyName("userID")]
    public required long UserId { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }

    [JsonPropertyName("createdAt")]
    public required long CreatedAt { get; init; }
}
