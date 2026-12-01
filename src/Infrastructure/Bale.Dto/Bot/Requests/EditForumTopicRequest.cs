using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record EditForumTopicRequest
{
    [JsonPropertyName("icon_custom_emoji_id")]
    public string? IconCustomEmojiId { get; init; }

    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("message_thread_id")]
    public required long MessageThreadId { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
