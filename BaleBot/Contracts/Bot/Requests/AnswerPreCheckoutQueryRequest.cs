using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record AnswerPreCheckoutQueryRequest
{
    [JsonPropertyName("pre_checkout_query_id")]
    public required string PreCheckoutQueryId { get; init; }

    [JsonPropertyName("ok")]
    public required bool Ok { get; init; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; init; }
}
