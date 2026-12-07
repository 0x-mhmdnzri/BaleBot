using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record InquireTransactionRequest
{
    [JsonPropertyName("transaction_id")]
    public required string TransactionId { get; init; }
}
