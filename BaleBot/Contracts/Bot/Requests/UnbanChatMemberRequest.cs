using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record UnbanChatMemberRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("only_if_banned")]
    public bool? OnlyIfBanned { get; init; }
}
