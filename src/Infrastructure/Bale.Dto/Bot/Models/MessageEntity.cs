using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record MessageEntity : WireModel
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("offset")]
    public required long Offset { get; init; }

    [JsonPropertyName("length")]
    public required long Length { get; init; }
}
