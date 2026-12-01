using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ChatMemberAdministrator : ChatMember
{

    [JsonPropertyName("can_delete_messages")]
    public required bool CanDeleteMessages { get; init; }

    [JsonPropertyName("can_manage_video_chats")]
    public required bool CanManageVideoChats { get; init; }

    [JsonPropertyName("can_restrict_members")]
    public required bool CanRestrictMembers { get; init; }

    [JsonPropertyName("can_promote_members")]
    public required bool CanPromoteMembers { get; init; }

    [JsonPropertyName("can_change_info")]
    public required bool CanChangeInfo { get; init; }

    [JsonPropertyName("can_invite_users")]
    public required bool CanInviteUsers { get; init; }

    [JsonPropertyName("can_post_stories")]
    public required bool CanPostStories { get; init; }

    [JsonPropertyName("can_post_messages")]
    public bool? CanPostMessages { get; init; }

    [JsonPropertyName("can_edit_messages")]
    public bool? CanEditMessages { get; init; }

    [JsonPropertyName("can_pin_messages")]
    public bool? CanPinMessages { get; init; }
}
