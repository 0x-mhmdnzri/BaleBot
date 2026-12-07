using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record AskReviewRequest
{
    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("delay_seconds")]
    public required long DelaySeconds { get; init; }
}
