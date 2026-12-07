using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record ReplyKeyboardRemove : KeyboardMarkup
{
    [JsonPropertyName("remove_keyboard")]
    public required bool RemoveKeyboard { get; init; }
}
