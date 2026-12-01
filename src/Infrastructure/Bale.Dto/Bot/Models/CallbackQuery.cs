using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record CallbackQuery : WireModel
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("from")]
    public required User From { get; init; }

    [JsonPropertyName("message")]
    public Message? Message { get; init; }

    [JsonPropertyName("data")]
    public string? Data { get; init; }
}
