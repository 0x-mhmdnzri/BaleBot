using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SetMyCommandsRequest
{
    [JsonPropertyName("commands")]
    public required BotCommand[] Commands { get; init; }
}
