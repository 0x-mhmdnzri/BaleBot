using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SendPhotoRequest
{
    [JsonPropertyName("chat_id")]
    public required StringOrInteger ChatId { get; init; }

    [JsonPropertyName("from_chat_id")]
    public StringOrInteger? FromChatId { get; init; }

    [JsonPropertyName("photo")]
    public required string Photo { get; init; }

    [JsonPropertyName("caption")]
    public string? Caption { get; init; }

    [JsonPropertyName("reply_to_message_id")]
    public long? ReplyToMessageId { get; init; }

    [JsonPropertyName("reply_markup")]
    public KeyboardMarkup? ReplyMarkup { get; init; }

    [JsonPropertyName("message_thread_id")]
    public long? MessageThreadId { get; init; }
}
