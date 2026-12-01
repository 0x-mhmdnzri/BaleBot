using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SetChatPhotoRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("photo")]
    public required string Photo { get; init; }
}
