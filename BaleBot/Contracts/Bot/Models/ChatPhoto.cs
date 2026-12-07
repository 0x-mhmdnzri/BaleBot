using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ChatPhoto : WireModel
{
    [JsonPropertyName("small_file_id")]
    public required string SmallFileId { get; init; }

    [JsonPropertyName("small_file_unique_id")]
    public required string SmallFileUniqueId { get; init; }

    [JsonPropertyName("big_file_id")]
    public required string BigFileId { get; init; }

    [JsonPropertyName("big_file_unique_id")]
    public required string BigFileUniqueId { get; init; }
}
