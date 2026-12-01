using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record UploadStickerFileRequest
{
    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("sticker")]
    public required string Sticker { get; init; }
}
