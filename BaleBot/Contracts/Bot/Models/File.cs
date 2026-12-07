using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record File : WireModel
{
    [JsonPropertyName("file_id")]
    public required string FileId { get; init; }

    [JsonPropertyName("file_unique_id")]
    public required string FileUniqueId { get; init; }

    [JsonPropertyName("file_size")]
    public long? FileSize { get; init; }

    [JsonPropertyName("file_path")]
    public string? FilePath { get; init; }
}
