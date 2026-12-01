using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record PinChatMessageRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("message_id")]
    public required long MessageId { get; init; }
}
