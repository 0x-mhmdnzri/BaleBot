using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bale.Client;

public sealed record SafirError : WireModel
{
    [JsonPropertyName("phone_number")] public string? PhoneNumber { get; init; }
    [JsonPropertyName("code")] public int? Code { get; init; }
    [JsonPropertyName("description")] public string? Description { get; init; }
}

public sealed record SafirSendResult : WireModel
{
    [JsonPropertyName("message_id")] public required string MessageId { get; init; }
    [JsonPropertyName("error_data")] public SafirError[]? ErrorData { get; init; }
}

public sealed record SafirUploadResult : WireModel
{
    [JsonPropertyName("file_id")] public required string FileId { get; init; }
    [JsonPropertyName("error")] public SafirError? Error { get; init; }
    [JsonPropertyName("error_data")] public JsonElement? ErrorData { get; init; }
}
