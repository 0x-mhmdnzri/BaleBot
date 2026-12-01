using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SetChatTitleRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("title")]
    public required string Title { get; init; }
}
