using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bale.Client;

public sealed partial class BaleClient
{
    public Task<SafirSendResult> SendSafirAsync(SafirSendRequest request, ISafirLedger ledger,
        TimeSpan timeout, CancellationToken cancellationToken) =>
        SendSafirAsync(JsonSerializer.SerializeToNode(request, Json)!.AsObject(), ledger, timeout, cancellationToken);

    public async Task<SafirSendResult> SendSafirAsync(JsonObject request,
        ISafirLedger ledger, TimeSpan timeout, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var body = SafirRequest.Prepare(request);
        var key = SafirKey();
        var canonical = Canonical(WithoutNulls(body))!.ToJsonString(Json);
        var digest = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(canonical)));
        var id = body["request_id"]!.GetValue<string>();
        if (ledger.Reserve(id, digest) is string previous)
            return new() { MessageId = previous };
        var value = await ExchangeAsync("send_message", true, timeout,
            () => NewSafir("send_message", JsonContent(body), key), (response, root) => ReadSafir(response, root, false),
            cancellationToken);
        var result = value.Deserialize<SafirSendResult>(Json)!;
        ledger.Complete(id, result.MessageId);
        return result;
    }

    public async Task<SafirUploadResult> UploadSafirAsync(string path, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var key = SafirKey();
        var file = new FileInfo(path);
        Validation.Check(file.Exists && file.Length <= 500_000_000 &&
            (file.Attributes & FileAttributes.ReparsePoint) == 0, "Invalid Safir upload, maximum 500 MB.");
        var value = await ExchangeAsync("upload_file", false, timeout,
            () => NewSafir("upload_file", Multipart(new(), new Dictionary<string, string> { ["file"] = path },
                new Dictionary<string, long> { ["file"] = 500_000_000 }), key),
            (response, root) => ReadSafir(response, root, true), cancellationToken);
        return value.Deserialize<SafirUploadResult>(Json)!;
    }

    private string SafirKey()
    {
        if (string.IsNullOrWhiteSpace(safirKey) || safirKey.Any(c => c < 33 || c > 126))
            throw new ConfigurationException("Supply BALE_SAFIR_ACCESS_KEY through the environment.");
        return safirKey;
    }

    private static HttpRequestMessage NewSafir(string operation, HttpContent content, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "https://safir.bale.ai/api/v3/" + operation) { Content = content };
        request.Headers.Add("api-access-key", key);
        return request;
    }

    private static JsonElement ReadSafir(HttpResponseMessage response, JsonElement root, bool upload)
    {
        static JsonElement Property(JsonElement obj, string name) =>
            obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? value : default;
        var data = Property(root, "error_data");
        var error = upload ? Property(root, "error") : default;
        if (data.ValueKind == JsonValueKind.Array && data.GetArrayLength() > 0)
            error = data[0];
        else if (data.ValueKind == JsonValueKind.Object)
            error = data;
        var code = Property(error, "code");
        int? number = code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var n) ? n : null;
        if (!response.IsSuccessStatusCode)
            throw new BaleException("http", "Safir rejected the HTTP request.", (int)response.StatusCode, number, RetryHeader(response));
        if (error.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null))
            throw new BaleException("provider", "Safir rejected the operation.", (int)response.StatusCode, number, RetryHeader(response));
        if (Property(root, upload ? "file_id" : "message_id") is var id &&
            (id.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(id.GetString())))
            throw new BaleException("protocol", "Safir response lacks a success identifier.");
        return root;
    }

    private static JsonNode? Canonical(JsonNode? value) => value switch
    {
        JsonObject obj => new JsonObject(obj.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new KeyValuePair<string, JsonNode?>(x.Key, Canonical(x.Value)))),
        JsonArray array => new JsonArray(array.Select(Canonical).ToArray()),
        _ => value?.DeepClone()
    };
}
