using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record StickerSet : WireModel
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("stickers")]
    public required Sticker[] Stickers { get; init; }

    [JsonPropertyName("thumbnail")]
    public PhotoSize? Thumbnail { get; init; }
}
