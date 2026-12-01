using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record RevokeChatInviteLinkRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("invite_link")]
    public required string InviteLink { get; init; }
}
