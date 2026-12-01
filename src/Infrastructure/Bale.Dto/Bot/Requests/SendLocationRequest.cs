using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendLocationRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("latitude")]
    public required double Latitude { get; init; }

    [JsonPropertyName("longitude")]
    public required double Longitude { get; init; }

    [JsonPropertyName("horizontal_accuracy")]
    public double? HorizontalAccuracy { get; init; }

    [JsonPropertyName("reply_to_message_id")]
    public long? ReplyToMessageId { get; init; }

    [JsonPropertyName("reply_markup")]
    public KeyboardMarkup? ReplyMarkup { get; init; }
}
