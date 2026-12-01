using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record InputMediaAudio : InputMedia
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("media")]
    public required string Media { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    [JsonPropertyName("caption")]
    public string? Caption { get; init; }

    [JsonPropertyName("duration")]
    public long? Duration { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }
}
