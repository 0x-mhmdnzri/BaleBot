using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SuccessfulPayment : WireModel
{
    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("total_amount")]
    public required long TotalAmount { get; init; }

    [JsonPropertyName("invoice_payload")]
    public required string InvoicePayload { get; init; }

    [JsonPropertyName("telegram_payment_charge_id")]
    public required string TelegramPaymentChargeId { get; init; }

    [JsonPropertyName("provider_payment_charge_id")]
    public required string ProviderPaymentChargeId { get; init; }
}
