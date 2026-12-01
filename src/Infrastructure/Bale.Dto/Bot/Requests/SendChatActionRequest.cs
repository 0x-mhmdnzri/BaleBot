using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendChatActionRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("action")]
    public required string Action { get; init; }
}
