using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record CopyTextButton : WireModel
{
    [JsonPropertyName("text")]
    public required string Text { get; init; }
}
