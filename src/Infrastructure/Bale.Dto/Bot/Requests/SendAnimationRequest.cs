using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendAnimationRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("animation")]
    public required string Animation { get; init; }

    [JsonPropertyName("reply_to_message_id")]
    public long? ReplyToMessageId { get; init; }

    [JsonPropertyName("reply_markup")]
    public KeyboardMarkup? ReplyMarkup { get; init; }

    [JsonPropertyName("message_thread_id")]
    public long? MessageThreadId { get; init; }
}
