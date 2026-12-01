using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ChatMemberRestricted : ChatMember
{

    [JsonPropertyName("is_member")]
    public required bool IsMember { get; init; }

    [JsonPropertyName("can_send_messages")]
    public required bool CanSendMessages { get; init; }

    [JsonPropertyName("can_send_audios")]
    public required bool CanSendAudios { get; init; }

    [JsonPropertyName("can_send_documents")]
    public required bool CanSendDocuments { get; init; }

    [JsonPropertyName("can_send_photos")]
    public required bool CanSendPhotos { get; init; }

    [JsonPropertyName("can_send_videos")]
    public required bool CanSendVideos { get; init; }

    [JsonPropertyName("can_change_info")]
    public required bool CanChangeInfo { get; init; }

    [JsonPropertyName("can_invite_users")]
    public required bool CanInviteUsers { get; init; }

    [JsonPropertyName("can_pin_messages")]
    public required bool CanPinMessages { get; init; }
}
