using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendMediaGroupRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("media")]
    public required InputMedia[] Media { get; init; }

    [JsonPropertyName("reply_to_message_id")]
    public long? ReplyToMessageId { get; init; }
}
