using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Voice : WireModel
{
    [JsonPropertyName("file_id")]
    public required string FileId { get; init; }

    [JsonPropertyName("file_unique_id")]
    public required string FileUniqueId { get; init; }
}
