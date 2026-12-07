using System.Text.Json.Serialization;
using Bale.Client;

namespace Bale.Core;

public sealed record MiniAppUser : WireModel
{
    [JsonPropertyName("id")] public required long Id { get; init; }
    [JsonPropertyName("first_name")] public required string FirstName { get; init; }
    [JsonPropertyName("username")] public string? Username { get; init; }
    [JsonPropertyName("allows_write_to_pm")] public bool? AllowsWriteToPm { get; init; }
    [JsonPropertyName("photo_url")] public string? PhotoUrl { get; init; }
}

public sealed record MiniAppIdentity(MiniAppUser User, long AuthDate, string? QueryId, string Hash,
    string? StartParam);
