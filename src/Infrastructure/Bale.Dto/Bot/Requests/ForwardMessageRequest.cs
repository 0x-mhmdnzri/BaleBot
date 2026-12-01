using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ForwardMessageRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("from_chat_id")]
    public required StringOrInteger FromChatId { get; init; }

    [JsonPropertyName("message_id")]
    public required long MessageId { get; init; }
}
