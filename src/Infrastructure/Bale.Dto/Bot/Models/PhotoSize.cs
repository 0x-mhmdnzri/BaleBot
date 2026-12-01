using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record PhotoSize : WireModel
{
    [JsonPropertyName("file_id")]
    public required string FileId { get; init; }

    [JsonPropertyName("file_unique_id")]
    public required string FileUniqueId { get; init; }

    [JsonPropertyName("width")]
    public required long Width { get; init; }

    [JsonPropertyName("height")]
    public required long Height { get; init; }

    [JsonPropertyName("file_size")]
    public long? FileSize { get; init; }
}
