using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record PreCheckoutQuery : WireModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("from")]
    public required User From { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("total_amount")]
    public required long TotalAmount { get; init; }

    [JsonPropertyName("invoice_payload")]
    public required string InvoicePayload { get; init; }
}
