using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record GetChatAdministratorsRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }
}
