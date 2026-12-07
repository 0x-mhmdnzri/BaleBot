using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public abstract record WireModel
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalFields { get; init; }
}
