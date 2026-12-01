using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record Location : WireModel
{
    [JsonPropertyName("longitude")]
    public required double Longitude { get; init; }

    [JsonPropertyName("latitude")]
    public required double Latitude { get; init; }
}
