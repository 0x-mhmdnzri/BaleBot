using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record AnswerCallbackQueryRequest
{
    [JsonPropertyName("callback_query_id")]
    public required string CallbackQueryId { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("show_alert")]
    public bool? ShowAlert { get; init; }
}
