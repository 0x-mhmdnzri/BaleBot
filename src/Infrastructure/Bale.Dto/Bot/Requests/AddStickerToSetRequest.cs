using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record AddStickerToSetRequest
{
    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("sticker")]
    public required JsonElement Sticker { get; init; }
}
