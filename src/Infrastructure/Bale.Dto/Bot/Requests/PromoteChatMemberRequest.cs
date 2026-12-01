using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record PromoteChatMemberRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("can_change_info")]
    public bool? CanChangeInfo { get; init; }

    [JsonPropertyName("can_post_messages")]
    public bool? CanPostMessages { get; init; }

    [JsonPropertyName("can_edit_messages")]
    public bool? CanEditMessages { get; init; }

    [JsonPropertyName("can_delete_messages")]
    public bool? CanDeleteMessages { get; init; }

    [JsonPropertyName("can_manage_video_chats")]
    public bool? CanManageVideoChats { get; init; }

    [JsonPropertyName("can_invite_users")]
    public bool? CanInviteUsers { get; init; }

    [JsonPropertyName("can_restrict_members")]
    public bool? CanRestrictMembers { get; init; }
}
