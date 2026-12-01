using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ChatFullInfo : WireModel
{
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("first_name")]
    public string? FirstName { get; init; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; init; }

    [JsonPropertyName("photo")]
    public ChatPhoto? Photo { get; init; }

    [JsonPropertyName("bio")]
    public string? Bio { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("invite_link")]
    public string? InviteLink { get; init; }

    [JsonPropertyName("linked_chat_id")]
    public string? LinkedChatId { get; init; }
}
