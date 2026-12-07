using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record EditMessageTextRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("message_id")]
    public required long MessageId { get; init; }

    [JsonPropertyName("text")]
    public required string Text { get; init; }

    [JsonPropertyName("reply_markup")]
    public InlineKeyboardMarkup? ReplyMarkup { get; init; }
}
