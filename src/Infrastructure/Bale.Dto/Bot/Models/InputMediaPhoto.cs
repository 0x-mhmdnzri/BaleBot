using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record InputMediaPhoto : InputMedia
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("media")]
    public required string Media { get; init; }

    [JsonPropertyName("caption")]
    public string? Caption { get; init; }
}
