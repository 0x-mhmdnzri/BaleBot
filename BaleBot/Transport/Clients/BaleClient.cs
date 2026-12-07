using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Bale.Client;

public sealed class ConfigurationException(string message) : Exception(message);

public sealed class BaleException(string kind, string message, int? httpStatus = null,
    int? providerCode = null, long? retryAfter = null) : Exception(message)
{
    public string Kind { get; } = kind;
    public int? HttpStatus { get; } = httpStatus;
    public int? ProviderCode { get; } = providerCode;
    public long? RetryAfter { get; } = retryAfter;
}

public sealed partial class BaleClient(HttpClient http, ILogger<BaleClient> log, string? botToken,
    string? businessToken = null, string? safirKey = null)
{
    private static readonly Meter Meter = new("Bale.Client");
    private static readonly Counter<long> Attempts = Meter.CreateCounter<long>("bale.http.attempts");
    private static readonly Counter<long> Throttled = Meter.CreateCounter<long>("bale.http.throttled");
    private static readonly Histogram<double> Latency = Meter.CreateHistogram<double>("bale.http.duration", "ms");

    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static HttpClient NewHttpClient() => new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
    }) { Timeout = Timeout.InfiniteTimeSpan };

    public static Operation Find(string method) => Catalog.Bot.SingleOrDefault(x => x.Method == method)
        ?? throw new ValidationException("Unknown documented Bot API method.");

    public static Dictionary<string, long> Prepare(Operation operation, JsonObject request,
        IReadOnlyDictionary<string, string> files, bool business = false)
    {
        if (business)
            Validation.Check(Catalog.Business.Contains(operation.Method), "Operation is unavailable in Business API.");
        var limits = Validation.Bot(operation, request, files, business);
        foreach (var (part, path) in files)
        {
            var file = new FileInfo(path);
            Validation.Check(file.Exists && file.Length <= limits[part] &&
                (file.Attributes & FileAttributes.ReparsePoint) == 0, "Upload file is missing, invalid, or oversized.");
        }
        return limits;
    }

    public async Task<JsonElement> CallAsync(Operation operation, JsonObject request,
        IReadOnlyDictionary<string, string>? files, bool business, TimeSpan timeout, CancellationToken cancellationToken)
    {
        request = (JsonObject)request.DeepClone();
        files ??= new Dictionary<string, string>();
        var limits = Prepare(operation, request, files, business);
        var token = Token(business ? businessToken : botToken);
        var url = $"https://tapi.bale.ai/{(business ? "business/" : "")}bot{token}/{operation.Method}";
        var retry = operation.ReadOnly && !(operation.Method == "getUpdates" && request["offset"]?.GetValue<long>() < 0);
        var value = await ExchangeAsync(operation.Method, retry, timeout,
            () => new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = files.Count == 0 ? JsonContent(request) : Multipart(request, files, limits)
            }, ReadBot, cancellationToken);
        try
        {
            var modeled = value.Deserialize(operation.Result, Json) ?? throw new JsonException();
            if (modeled is false && operation.Result == typeof(bool))
                throw new BaleException("provider", "Bale returned a negative operation result.");
        }
        catch (JsonException)
        {
            throw new BaleException("protocol", "Bale returned an invalid success result.");
        }
        return value;
    }

    public async Task<T> SendTypedAsync<T>(string method, object request, IReadOnlyDictionary<string, string>? files,
        CancellationToken cancellationToken, bool business = false)
    {
        var body = JsonSerializer.SerializeToNode(request, Json)!.AsObject();
        var response = await CallAsync(Find(method), body, files, business, TimeSpan.FromSeconds(files?.Count > 0 ? 120 : 60), cancellationToken);
        return response.Deserialize<T>(Json)!;
    }

    public async Task DownloadAsync(string fileId, string directory, string name, CancellationToken cancellationToken)
    {
        ValidateDownloadName(name);
        var finalPath = Path.Combine(directory, name);
        if (System.IO.File.Exists(finalPath))
            throw new IOException("The download target already exists.");
        var token = Token(botToken);
        var file = await GetFileAsync(new() { FileId = fileId }, cancellationToken);
        Validation.Check(file.FileSize is null or <= 20_000_000, "File exceeds the documentary download limit.");
        var segments = file.FilePath?.Split('/') ?? [];
        if (segments.Length == 0 || segments.Any(s => s is "" or "." or ".." || s.Contains('\\') || s.Contains('%')))
            throw new BaleException("protocol", "Bale returned an unsafe file path.");
        var path = string.Join('/', segments.Select(Uri.EscapeDataString));
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $".{Guid.NewGuid():N}.part");
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            using var response = await http.GetAsync($"https://tapi.bale.ai/file/bot{token}/{path}",
                HttpCompletionOption.ResponseHeadersRead, budget.Token);
            if (!response.IsSuccessStatusCode)
                throw new BaleException("http", "Bale rejected the download.", (int)response.StatusCode);
            await using (var output = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
                await CopyBoundedAsync(response.Content, output, 20_000_000, budget.Token);
            System.IO.File.Move(tempPath, finalPath);
        }
        catch (HttpRequestException)
        {
            throw new BaleException("transport", "Download transport failed.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BaleException("timeout", "Download timed out.");
        }
        finally
        {
            System.IO.File.Delete(tempPath);
        }
    }

    public static void ValidateDownloadName(string name) =>
        Validation.Check(name.Length > 0 && name != "." && name != ".." && name == Path.GetFileName(name) &&
            !name.Any(c => c is '/' or '\\' or ':') && !name.EndsWith('.') && !name.EndsWith(' ') &&
            name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !ReservedDeviceName(name),
            "Choose a safe download filename.");

    private static bool ReservedDeviceName(string name)
    {
        var stem = name.Split('.')[0].TrimEnd().ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            (char.IsAsciiDigit(stem[3]) || stem[3] is '¹' or '²' or '³');
    }

    private async Task<JsonElement> ExchangeAsync(string method, bool retry, TimeSpan timeout,
        Func<HttpRequestMessage> create, Func<HttpResponseMessage, JsonElement, JsonElement> read,
        CancellationToken cancellationToken)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(timeout);
        var elapsed = Stopwatch.StartNew();
        for (var attempt = 1; ; attempt++)
        {
            BaleException error;
            try
            {
                using var request = create();
                using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, budget.Token);
                using var bytes = new MemoryStream();
                await CopyBoundedAsync(response.Content, bytes, 8_000_000, budget.Token);
                JsonElement result;
                try
                {
                    using var payload = JsonDocument.Parse(bytes.GetBuffer().AsMemory(0, (int)bytes.Length));
                    result = read(response, payload.RootElement).Clone();
                }
                catch (JsonException) when (!response.IsSuccessStatusCode)
                {
                    throw new BaleException("http", "Bale rejected the HTTP request.", (int)response.StatusCode,
                        retryAfter: RetryHeader(response));
                }
                Attempts.Add(1, new KeyValuePair<string, object?>("operation", method),
                    new KeyValuePair<string, object?>("outcome", "success"));
                Latency.Record(elapsed.Elapsed.TotalMilliseconds, new KeyValuePair<string, object?>("operation", method));
                log.Log(method == "getUpdates" ? LogLevel.Debug : LogLevel.Information,
                    "Bale {Operation} succeeded in {ElapsedMs} ms on attempt {Attempt}.", method, elapsed.ElapsedMilliseconds, attempt);
                return result;
            }
            catch (BaleException ex) { error = ex; }
            catch (JsonException) { error = new("protocol", "Bale returned an invalid response."); }
            catch (HttpRequestException) { error = new("transport", "Bale transport failed. A submitted mutation may have succeeded."); }
            catch (IOException) { error = new("transport", "Bale transfer failed. A submitted mutation may have succeeded."); }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            { error = new("timeout", "Bale request timed out. A submitted mutation may have succeeded."); }

            Attempts.Add(1, new KeyValuePair<string, object?>("operation", method),
                new KeyValuePair<string, object?>("outcome", error.Kind));
            if (error.HttpStatus == 429 || error.ProviderCode == 429 || method == "send_message" && error.ProviderCode == 3)
                Throttled.Add(1, new KeyValuePair<string, object?>("operation", method));
            log.LogWarning("Bale {Operation} outcome {Kind}, HTTP {Status}, provider {Code}, attempt {Attempt}, {ElapsedMs} ms.",
                method, error.Kind, error.HttpStatus, error.ProviderCode, attempt, elapsed.ElapsedMilliseconds);
            var transient = error.Kind == "transport" || (method == "send_message" && error.ProviderCode is 2 or 3) ||
                error.ProviderCode is not (4 or 8 or 17 or 20 or 21) &&
                (error.HttpStatus is 429 or >= 500 || error.ProviderCode is 429 or >= 500);
            if (!retry || !transient || attempt >= 3 || budget.IsCancellationRequested)
            {
                Latency.Record(elapsed.Elapsed.TotalMilliseconds, new KeyValuePair<string, object?>("operation", method));
                throw error;
            }
            if (error.RetryAfter is > 60)
                throw error;
            var delay = error.RetryAfter is >= 0 ? TimeSpan.FromSeconds(error.RetryAfter.Value) :
                TimeSpan.FromMilliseconds(200 * attempt + Random.Shared.Next(200));
            try { await Task.Delay(delay, budget.Token); }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            { throw new BaleException("timeout", "Bale retry budget expired."); }
        }
    }

    private static JsonElement ReadBot(HttpResponseMessage response, JsonElement root)
    {
        var code = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error_code", out var errorCode)
            && errorCode.ValueKind == JsonValueKind.Number && errorCode.TryGetInt32(out var n) ? n : (int?)null;
        var retry = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("parameters", out var parameters) &&
            parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("retry_after", out var seconds) &&
            seconds.ValueKind == JsonValueKind.Number && seconds.TryGetInt64(out var duration) ? duration : RetryHeader(response);
        if (!response.IsSuccessStatusCode)
            throw new BaleException("http", "Bale rejected the HTTP request.", (int)response.StatusCode, code, retry);
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("ok", out var ok) ||
            ok.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new BaleException("protocol", "Bale response lacks a Boolean ok field.");
        if (!ok.GetBoolean())
            throw new BaleException("provider", "Bale rejected the API operation.", (int)response.StatusCode, code, retry);
        if (!root.TryGetProperty("result", out var result) || result.ValueKind == JsonValueKind.Null)
            throw new BaleException("protocol", "Bale response lacks a success result.");
        return result;
    }

    private static long? RetryHeader(HttpResponseMessage response) =>
        response.Headers.RetryAfter?.Delta is TimeSpan delta ? (long)Math.Ceiling(delta.TotalSeconds) : null;

    public static string Token(string? value)
    {
        var colon = value?.IndexOf(':') ?? -1;
        if (colon < 1 || colon == value!.Length - 1 || !value[..colon].All(char.IsAsciiDigit) ||
            !value[(colon + 1)..].All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
            throw new ConfigurationException("A valid bot token must be supplied through the environment.");
        return value;
    }

    private static StringContent JsonContent(JsonObject value) =>
        new(WithoutNulls(value)!.ToJsonString(Json), Encoding.UTF8, "application/json");

    internal static JsonNode? WithoutNulls(JsonNode? value) => value switch
    {
        JsonObject obj => new JsonObject(obj.Where(entry => entry.Value is not null).Select(entry =>
            new KeyValuePair<string, JsonNode?>(entry.Key, WithoutNulls(entry.Value)))),
        JsonArray array => new JsonArray(array.Select(WithoutNulls).ToArray()),
        _ => value?.DeepClone()
    };

    private static MultipartFormDataContent Multipart(JsonObject request, IReadOnlyDictionary<string, string> files,
        IReadOnlyDictionary<string, long> limits)
    {
        var body = new MultipartFormDataContent();
        try
        {
            foreach (var (key, value) in request)
            {
                if (value is null)
                    continue;
                var text = value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : WithoutNulls(value)!.ToJsonString(Json);
                if (files.ContainsKey(key) && text == "attach://" + key)
                    continue;
                body.Add(new StringContent(text, Encoding.UTF8), key);
            }
            foreach (var (part, path) in files)
            {
                var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, true);
                var fileContent = new StreamContent(stream);
                try
                {
                    Validation.Check(stream.Length <= limits[part], "Upload file exceeds its limit.");
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    body.Add(fileContent, part, Path.GetFileName(path));
                }
                catch { fileContent.Dispose(); throw; }
            }
            return body;
        }
        catch { body.Dispose(); throw; }
    }

    private static async Task CopyBoundedAsync(HttpContent content, Stream destination, int limit, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > limit)
            throw new BaleException("protocol", "Response exceeds the size limit.");
        await using var source = await content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[65536];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > limit)
                throw new BaleException("protocol", "Response exceeds the size limit.");
            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
    }
}
