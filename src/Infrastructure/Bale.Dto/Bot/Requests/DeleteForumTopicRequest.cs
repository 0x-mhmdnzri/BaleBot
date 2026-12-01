using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record DeleteForumTopicRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("message_thread_id")]
    public required long MessageThreadId { get; init; }
}
