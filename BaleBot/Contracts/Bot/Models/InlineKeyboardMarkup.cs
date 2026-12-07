using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record InlineKeyboardMarkup : KeyboardMarkup
{
    [JsonPropertyName("inline_keyboard")]
    public required InlineKeyboardButton[][] InlineKeyboard { get; init; }
}
