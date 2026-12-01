using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record User : WireModel
{
    [JsonPropertyName("id")]
    public required long Id { get; init; }

    [JsonPropertyName("is_bot")]
    public required bool IsBot { get; init; }

    [JsonPropertyName("first_name")]
    public required string FirstName { get; init; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; init; }

    [JsonPropertyName("username")]
    public string? Username { get; init; }

    [JsonPropertyName("language_code")]
    public string? LanguageCode { get; init; }

    [JsonPropertyName("has_main_web_app")]
    public bool? HasMainWebApp { get; init; }

    [JsonPropertyName("has_topics_enabled")]
    public bool? HasTopicsEnabled { get; init; }

    [JsonPropertyName("allows_users_to_create_topics")]
    public bool? AllowsUsersToCreateTopics { get; init; }
}
