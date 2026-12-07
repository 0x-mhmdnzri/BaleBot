using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SetChatDescriptionRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }
}
