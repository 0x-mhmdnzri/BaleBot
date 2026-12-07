using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Animation : WireModel
{
    [JsonPropertyName("file_id")]
    public required string FileId { get; init; }

    [JsonPropertyName("file_unique_id")]
    public required string FileUniqueId { get; init; }

    [JsonPropertyName("width")]
    public required long Width { get; init; }

    [JsonPropertyName("height")]
    public required long Height { get; init; }

    [JsonPropertyName("duration")]
    public required long Duration { get; init; }

    [JsonPropertyName("thumbnail")]
    public PhotoSize? Thumbnail { get; init; }

    [JsonPropertyName("file_name")]
    public string? FileName { get; init; }

    [JsonPropertyName("mime_type")]
    public string? MimeType { get; init; }

    [JsonPropertyName("file_size")]
    public long? FileSize { get; init; }
}
