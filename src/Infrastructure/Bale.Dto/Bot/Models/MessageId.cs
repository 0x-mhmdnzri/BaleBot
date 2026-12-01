using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record MessageId : WireModel
{
    [JsonPropertyName("message_id")]
    public required long Id { get; init; }
}
