using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ForumTopic : WireModel
{
    [JsonPropertyName("message_thread_id")]
    public required long MessageThreadId { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }
}
