using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Contact : WireModel
{
    [JsonPropertyName("phone_number")]
    public required string PhoneNumber { get; init; }

    [JsonPropertyName("first_name")]
    public required string FirstName { get; init; }

    [JsonPropertyName("last_name")]
    public string? LastName { get; init; }

    [JsonPropertyName("user_id")]
    public long? UserId { get; init; }
}
