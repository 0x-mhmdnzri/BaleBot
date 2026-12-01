using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging;

namespace Bale.Cli;

public sealed partial class Workbench(TextReader input, TextWriter output, TextWriter error, ILoggerFactory logs,
    HttpMessageHandler? testHandler = null) : IDisposable
{
    private readonly HttpClient http = testHandler is null ? BaleClient.NewHttpClient() : new HttpClient(testHandler);
    private readonly TextWriter sessionOutput = TextWriter.Synchronized(output);
    private static readonly Dictionary<string, string> UpdateAliases = new(StringComparer.Ordinal)
    {
        ["updates get"] = "getUpdates", ["updates webhook-set"] = "setWebhook",
        ["updates webhook-delete"] = "deleteWebhook", ["updates webhook-info"] = "getWebhookInfo"
    };

    public async Task<int> RunAsync(string[] args, bool interactive, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (args.Length == 0 && interactive)
                return await InteractiveAsync("default", false, cancellationToken);
            var options = new Arguments(args);
            var command = string.Join(' ', options.Words);
            var globals = Globals.Read(options);
            var settings = BaleSettings.FromEnvironment(globals.Profile);
            if (command.Length == 0)
                command = globals.Help ? "help" : "demo";
            if (command == "help" || globals.Help)
            {
                Help(command, globals.Json);
                return 0;
            }
            if (command is "doctor" or "messages recipients" || globals.ExecuteLive)
                settings = LoadLocalBotSettings(settings);
            return await DispatchAsync(command, options, globals, settings, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            error.WriteLine("Cancelled.");
            return 130;
        }
        catch (ConfigurationException ex) { error.WriteLine(ex.Message); return 3; }
        catch (ValidationException ex) { error.WriteLine(ex.Message); return 2; }
        catch (Exception ex) when (ex is JsonException or FormatException or ArgumentException or InvalidOperationException)
        { error.WriteLine("Invalid input shape, format, or local runtime setting."); return 2; }
        catch (BaleException ex)
        {
            var status = ex.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? "-";
            var code = ex.ProviderCode?.ToString(CultureInfo.InvariantCulture) ?? "-";
            error.WriteLine($"{ex.Kind}. {ex.Message} HTTP={status} provider={code}");
            return ex.Kind is "transport" or "timeout" or "protocol" ? 5 : 4;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        { error.WriteLine("Local storage operation failed. Check path, permissions, lock and state key."); return 5; }
        catch (DllNotFoundException)
        { error.WriteLine("Install the operating system SQLite library."); return 3; }
    }

    private async Task<int> DispatchAsync(string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "menu":
                options.Complete();
                return await InteractiveAsync(globals.Profile, globals.DryRun, cancellationToken);
            case "coverage":
                options.Complete();
                await PrintCoverageAsync(globals.Json, cancellationToken);
                return 0;
            case "doctor":
                options.Complete();
                Print(new { settings.Profile, runtime = Environment.Version.ToString(), bot = settings.BotToken is not null,
                    business = settings.BusinessToken is not null, safir = settings.SafirKey is not null,
                    durableState = settings.StateKey is not null });
                return 0;
            case "demo":
                options.Complete();
                await DemoAsync(cancellationToken);
                return 0;
            case "links build":
                var link = LocalTools.Link(options.Need("type"), options.Take("target"), options.Take("value"),
                    options.Take("name"), options.Take("mode"), options.Flag("legacy-share"));
                options.Complete();
                if (globals.Json) Print(new { link }); else output.WriteLine(link);
                return 0;
            case "format preview":
                var formatted = LocalTools.Format(options.Need("style"), options.Need("text"), options.Take("target"));
                options.Complete();
                if (globals.Json) Print(new { formatted }); else output.WriteLine(formatted);
                return 0;
            case "miniapp validate":
            case "miniapp serve":
                return await RunMiniAppCommandAsync(command, options, globals, settings, cancellationToken);
            case "updates inbox":
            case "updates listen":
            case "updates replay":
                return await RunUpdateCommandAsync(command, options, globals, settings, cancellationToken);
            case "messages recipients":
            case "messages compose":
            case "messages send":
                return await RunRecipientCommandAsync(command, options, globals, settings, cancellationToken);
            case "bot file download":
                return await RunDownloadAsync(options, globals, settings, cancellationToken);
            case "bot payment status":
            case "bot payment reconcile":
                return await RunPaymentCommandAsync(command, options, globals, settings, cancellationToken);
        }
        if (command.StartsWith("safir ", StringComparison.Ordinal))
            return await SafirAsync(command[6..], options, globals, settings, CreateClient(settings), cancellationToken);
        if (FindOperation(command, options) is { } operation)
            return await BotAsync(operation, command, options, globals, settings, cancellationToken);
        throw new ValidationException("Unknown command. Run help for the command list.");
    }

    private BaleClient CreateClient(BaleSettings settings) =>
        new(http, logs.CreateLogger<BaleClient>(), settings.BotToken, settings.BusinessToken, settings.SafirKey);

    private static Operation? FindOperation(string command, Arguments? options)
    {
        if (options is not null && command == "bot raw")
        {
            Validation.Check(options.Flag("raw"), "The raw command requires --raw.");
            return BaleClient.Find(options.Need("method"));
        }
        if (UpdateAliases.TryGetValue(command, out var method))
            return BaleClient.Find(method);
        return Catalog.Bot.SingleOrDefault(operation => command == "bot " + operation.Command ||
            Catalog.Business.Contains(operation.Method) && command == "business " + operation.Command);
    }

    private static JsonNode? Parse(string text) => JsonNode.Parse(text, default, new JsonDocumentOptions { MaxDepth = 32 });

    private static JsonNode Scalar(string value, string type) => type switch
    {
        "ChatId" or "StringOrInteger" => long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var id)
            ? Parse(id.ToString(CultureInfo.InvariantCulture))! : JsonValue.Create(value)!,
        "string" or "InputFile" => JsonValue.Create(value)!,
        _ => Parse(value) ?? throw new ValidationException("Expected a JSON value.")
    };

    private static async Task<string> ReadInputAsync(string path, int maxBytes, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 32768, true);
        Validation.Check(file.Length <= maxBytes, "Input file exceeds the local size limit.");
        using var reader = new StreamReader(file, detectEncodingFromByteOrderMarks: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        Validation.Check(text.Length <= maxBytes, "Input file exceeds the local size limit.");
        return text.TrimEnd('\r', '\n');
    }

    private static long Positive(string value, string name)
    {
        Validation.Check(long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0,
            $"Expected a positive --{name} value.");
        return number;
    }

    private static string TargetHint(JsonNode? node)
    {
        var value = node?.ToString();
        return value is null ? "n/a" : value.Length < 4 || !value.All(char.IsAsciiDigit) ? "***" : "***" + value[^3..];
    }

    private static void Confirm(Globals globals) => Validation.Check(globals.Confirm, "This operation requires --confirm.");

    private bool RequireLive(Globals globals, string operation)
    {
        if (globals.ExecuteLive)
            return true;
        Print(new { mode = globals.PreviewMode, globals.Profile, operation });
        return false;
    }

    private void Print<T>(T value) => sessionOutput.WriteLine(JsonSerializer.Serialize(value, BaleClient.Json));

    private static JsonNode? Redact(JsonNode? node, BaleSettings settings)
    {
        if (node is JsonArray array)
            return new JsonArray(array.Select(item => Redact(item, settings)).ToArray());
        if (node is JsonObject obj)
            return new JsonObject(obj.Select(entry => new KeyValuePair<string, JsonNode?>(entry.Key,
                (entry.Key.ToLowerInvariant() is "provider_token" or "invoice_payload" or "token" or "api-access-key" or
                "phone_number" or "webhook_secret" or "otp" or "initdata" ||
                entry.Key == "url" && entry.Value?.ToString() != "")
                    ? JsonValue.Create("[redacted]") : Redact(entry.Value, settings))));
        if (node?.GetValueKind() != JsonValueKind.String)
            return node?.DeepClone();
        var text = node.GetValue<string>();
        foreach (var secret in new[] { settings.BotToken, settings.BusinessToken, settings.ProviderToken,
            settings.SafirKey, settings.StateKey, settings.WebhookSecret }.Where(s => !string.IsNullOrEmpty(s)))
            text = text.Replace(secret!, "[redacted]", StringComparison.Ordinal);
        return JsonValue.Create(Phone().Replace(TokenPattern().Replace(text, "[redacted]"), "[redacted]"));
    }

    [GeneratedRegex(@"(?<!\d)(?:\+?98\d{10}|09\d{9})(?!\d)")]
    private static partial Regex Phone();
    [GeneratedRegex(@"\b[0-9]{5,}:[A-Za-z0-9_-]{20,}\b")]
    private static partial Regex TokenPattern();

    public void Dispose() => http.Dispose();

    private sealed record Globals(string Profile, TimeSpan Timeout, bool Live, bool DryRun, bool Confirm, bool Json, bool Help)
    {
        internal bool ExecuteLive => Live && !DryRun;
        internal string PreviewMode => DryRun ? "dry-run" : "offline";

        internal static Globals Read(Arguments options)
        {
            var time = Positive(options.Take("timeout") ?? "60", "timeout");
            Validation.Check(time <= 600, "Timeout must be between 1 and 600 seconds.");
            return new(options.Take("profile") ?? "default", TimeSpan.FromSeconds(time),
                options.Flag("live"), options.Flag("dry-run"), options.Flag("confirm"), options.Flag("json"),
                options.Flag("help"));
        }
    }
}
