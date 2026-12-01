using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record CreateInvoiceLinkRequest
{
    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("payload")]
    public required string Payload { get; init; }

    [JsonPropertyName("provider_token")]
    public required string ProviderToken { get; init; }

    [JsonPropertyName("prices")]
    public required LabeledPrice[] Prices { get; init; }
}
