using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ReplyKeyboardMarkup : KeyboardMarkup
{
    [JsonPropertyName("keyboard")]
    public required ReplyButton[][] Keyboard { get; init; }
}
