using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record CreateNewStickerSetRequest
{
    [JsonPropertyName("user_id")]
    public required long UserId { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("sticker")]
    public required JsonElement[] Sticker { get; init; }
}
