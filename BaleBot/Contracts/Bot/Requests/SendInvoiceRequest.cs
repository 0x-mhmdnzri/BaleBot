using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendInvoiceRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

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

    [JsonPropertyName("photo_url")]
    public string? PhotoUrl { get; init; }

    [JsonPropertyName("reply_to_message_id")]
    public long? ReplyToMessageId { get; init; }

    [JsonPropertyName("message_thread_id")]
    public long? MessageThreadId { get; init; }
}
