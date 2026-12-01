using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record BotCommand : WireModel
{
    [JsonPropertyName("command")]
    public required string Command { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }
}
