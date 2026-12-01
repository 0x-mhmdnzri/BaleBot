using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record GetFileRequest
{
    [JsonPropertyName("file_id")]
    public required string FileId { get; init; }
}
