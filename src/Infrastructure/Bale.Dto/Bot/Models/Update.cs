using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Update : WireModel
{
    [JsonPropertyName("update_id")]
    public required long UpdateId { get; init; }

    [JsonPropertyName("message")]
    public Message? Message { get; init; }

    [JsonPropertyName("edited_message")]
    public Message? EditedMessage { get; init; }

    [JsonPropertyName("callback_query")]
    public CallbackQuery? CallbackQuery { get; init; }

    [JsonPropertyName("pre_checkout_query")]
    public PreCheckoutQuery? PreCheckoutQuery { get; init; }
}
