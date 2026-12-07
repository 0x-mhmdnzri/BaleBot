using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private static readonly string[] SafirVariants =
        ["text", "media", "secure-text", "secure-media", "otp", "keyboard", "template", "secure-template", "upload", "batch"];

    private async Task<int> SafirAsync(string variant, Arguments options, Globals globals, BaleSettings settings,
        BaleClient client, CancellationToken cancellationToken)
    {
        Validation.Check(SafirVariants.Contains(variant), "Unknown Safir command.");
        if (variant == "upload")
        {
            var file = options.Need("path");
            options.Complete();
            var info = new FileInfo(file);
            Validation.Check(info.Exists && info.Length <= 500_000_000 &&
                (info.Attributes & FileAttributes.ReparsePoint) == 0, "Invalid Safir upload, maximum 500 MB.");
            if (!RequireLive(globals, "Safir upload")) return 0;
            error.WriteLine($"Profile {settings.Profile}, Safir upload.");
            var result = await client.UploadSafirAsync(file, globals.Timeout, cancellationToken);
            Print(Redact(new JsonObject { ["file_id"] = result.FileId }, settings));
            return 0;
        }
        var path = options.Need("request-file");
        options.Complete();
        var data = Parse(await ReadInputAsync(path, 1_048_576, cancellationToken));
        var requests = variant == "batch" ? (data as JsonArray)?.Select(x => SafirBody(x, variant)).ToArray()
            ?? throw new ValidationException("Batch file must contain an array of requests.")
            : [SafirBody(data, variant)];
        Validation.Check(requests.Length is >= 1 and <= 100, "Safir batch accepts 1–100 requests.");
        if (variant == "batch")
        {
            Validation.Check(requests.Select(r => r["request_id"]!.GetValue<string>()).Distinct(StringComparer.Ordinal).Count() == requests.Length,
                "Batch request IDs must be unique.");
            Validation.Check(requests.Select(r => (r["bot_id"]!.ToString(), r["phone_number"]!.GetValue<string>()))
                .Distinct().Count() == requests.Length, "Use one request per bot and recipient in a batch.");
        }
        if (!globals.ExecuteLive)
        {
            Print(new { mode = globals.PreviewMode, settings.Profile, operation = "safir " + variant, count = requests.Length });
            return 0;
        }
        Confirm(globals);
        error.WriteLine($"Profile {settings.Profile}, Safir {variant}, {requests.Length} recipient(s).");
        var ledger = new SafirLedger(settings.SafirDatabase);
        var results = new JsonArray();
        var stop = false;
        var failed = false;
        for (var index = 0; index < requests.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (stop) { results.Add(new JsonObject { ["index"] = index, ["status"] = "not_attempted" }); continue; }
            try
            {
                var result = await client.SendSafirAsync(requests[index], ledger, globals.Timeout, cancellationToken);
                var item = new JsonObject { ["index"] = index, ["status"] = "sent", ["message_id"] = result.MessageId };
                if (variant != "batch") { Print(Redact(item, settings)); return 0; }
                results.Add(item);
            }
            catch (BaleException ex) when (variant == "batch")
            {
                failed = true;
                results.Add(new JsonObject { ["index"] = index, ["status"] = ex.Kind, ["code"] = ex.ProviderCode });
                stop = ex.ProviderCode is 20 or 21 || ex.HttpStatus is 401 or 403;
            }
            catch (ValidationException) when (variant == "batch")
            {
                failed = true;
                results.Add(new JsonObject { ["index"] = index, ["status"] = "local_id_conflict" });
            }
        }
        Print(Redact(results, settings));
        return failed ? 6 : 0;
    }

    private static JsonObject SafirBody(JsonNode? node, string variant)
    {
        var request = node as JsonObject ?? throw new ValidationException("Safir request must be a JSON object.");
        if (request["bot_id"] is null && long.TryParse(Environment.GetEnvironmentVariable("BALE_SAFIR_BOT_ID"), out var configured))
            request["bot_id"] = Parse(configured.ToString(CultureInfo.InvariantCulture));
        var prepared = SafirRequest.Prepare(request);
        var data = prepared["message_data"]!.AsObject();
        var message = data["message"];
        var expected = variant switch
        {
            "text" or "secure-text" => message?["text"] is not null,
            "media" or "secure-media" => message?["file_id"] is not null,
            "otp" => data["otp_message"] is not null,
            "keyboard" => message?["reply_markup"] is not null,
            "template" or "secure-template" => data["template_message"] is not null,
            _ => true
        };
        Validation.Check(expected, "Safir body does not match the selected variant.");
        if (variant.StartsWith("secure-", StringComparison.Ordinal))
            data["is_secure"] = true;
        return prepared;
    }

    private async Task DemoAsync(CancellationToken cancellationToken)
    {
        using var demoHttp = new HttpClient(new DemoHandler());
        var client = new BaleClient(demoHttp, logs.CreateLogger<BaleClient>(), "1:offline");
        var me = await client.GetMeAsync(cancellationToken);
        var events = await client.GetUpdatesAsync(new(), cancellationToken);
        Print(new { mode = "offline-demo", bot = me.Username, greetings = events.Select(x => x.Message?.Text),
            operations = Catalog.Bot.Count(x => !x.Blocked), business = Catalog.Business.Count, safir = 2,
            link = LocalTools.Link("miniapp", "example_bot", "demo", "shop") });
    }

    private async Task PrintCoverageAsync(bool json, CancellationToken cancellationToken)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "api-coverage.md");
        var report = System.IO.File.Exists(path)
            ? await System.IO.File.ReadAllTextAsync(path, cancellationToken)
            : string.Join(Environment.NewLine, new[] { "API coverage from the local command catalog" }
                .Concat(Catalog.Bot.Select(operation =>
                    $"bot {operation.Command} | {operation.Method} | {(operation.Blocked ? "blocked" : "implemented")}"))
                .Concat(Catalog.Bot.Where(operation => Catalog.Business.Contains(operation.Method))
                    .Select(operation => $"business {operation.Command} | {operation.Method} | implemented"))
                .Concat(SafirVariants.Select(variant => $"safir {variant} | available")));
        if (json)
            Print(new { report });
        else
            output.WriteLine(report.TrimEnd());
    }

    private async Task<int> InteractiveAsync(string profile, bool dryRun, CancellationToken cancellationToken)
    {
        var commands = CommandNames().ToArray();
        (string Label, string[] Commands)[] features =
        [
            ("Offline demo", ["demo"]),
            ("Live inbox and replies (Bale)", ["updates inbox"]),
            ("Direct message and broadcast (Bale)", ["messages compose"]),
            ("Bot API", commands.Where(c => c.StartsWith("bot ", StringComparison.Ordinal) &&
                !c.StartsWith("bot payment ", StringComparison.Ordinal)).ToArray()),
            ("Business API", commands.Where(c => c.StartsWith("business ", StringComparison.Ordinal)).ToArray()),
            ("Safir", commands.Where(c => c.StartsWith("safir ", StringComparison.Ordinal)).ToArray()),
            ("Updates and webhooks", ["updates listen", "updates replay", .. UpdateAliases.Keys]),
            ("Payments", commands.Where(c => c.StartsWith("bot payment ", StringComparison.Ordinal)).ToArray()),
            ("Mini App", ["miniapp validate", "miniapp serve"]),
            ("Diagnostics, links and formatting", ["doctor", "coverage", "links build", "format preview"]),
            ("All commands", commands)
        ];
        while (!cancellationToken.IsCancellationRequested)
        {
            var selection = await ChooseAsync("Bale workbench. Choose a feature. Enter exits.",
                features.Select(f => f.Label).ToArray(), cancellationToken);
            if (selection < 0)
                return 0;
            var feature = features[selection];
            var selected = feature.Commands.Length == 1 ? 0 :
                await ChooseAsync($"{feature.Label}. Choose a command. Enter returns.", feature.Commands, cancellationToken);
            if (selected < 0)
                continue;
            var command = feature.Commands[selected];
            var arguments = command.Split(' ').ToList();
            try
            {
                if (command is "updates inbox" or "messages compose")
                    arguments.Add("--live");
                else if (command != "demo")
                {
                    Help(command, false);
                    output.WriteLine("Enter options. Add --live and --confirm where required.");
                    var line = await ReadOperatorLineAsync(cancellationToken);
                    if (line is null) return 0;
                    arguments.AddRange(Arguments.Tokenize(line));
                }
                if (!arguments.Any(value => value == "--profile" || value.StartsWith("--profile=", StringComparison.Ordinal)))
                    arguments.AddRange(["--profile", profile]);
                if (dryRun && !arguments.Contains("--dry-run"))
                    arguments.Add("--dry-run");
                if (await RunAsync(arguments.ToArray(), false, cancellationToken) == 130)
                    return 130;
            }
            catch (ValidationException ex) { error.WriteLine(ex.Message); }
        }
        return 130;
    }

    private async Task<int> ChooseAsync(string prompt, string[] labels, CancellationToken cancellationToken)
    {
        while (true)
        {
            output.WriteLine(prompt);
            for (var index = 0; index < labels.Length; index++)
                output.WriteLine($"{index + 1,2}  {labels[index]}");
            var line = await ReadOperatorLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line))
                return -1;
            if (int.TryParse(line, out var selection) && selection >= 1 && selection <= labels.Length)
                return selection - 1;
            error.WriteLine("Choose a listed number.");
        }
    }

    private static IEnumerable<string> CommandNames() => new[]
    {
        "demo", "coverage", "doctor", "links build", "format preview", "miniapp validate", "miniapp serve",
        "updates inbox", "updates listen", "updates replay", "updates webhook-info", "messages compose", "messages recipients",
        "messages send", "bot file download", "bot payment status",
        "bot payment reconcile", "bot raw"
    }.Concat(SafirVariants.Select(variant => "safir " + variant))
        .Concat(Catalog.Bot.Select(o => "bot " + o.Command))
        .Concat(Catalog.Bot.Where(o => Catalog.Business.Contains(o.Method)).Select(o => "business " + o.Command));

    private void Help(string command, bool json)
    {
        var operation = FindOperation(command, null);
        const string flags = "--live --dry-run --confirm --json --profile NAME --timeout SECONDS --help";
        if (operation is not null)
        {
            var invoice = operation.Method is "sendInvoice" or "createInvoiceLink";
            var fields = operation.Fields.Where(f => !invoice || f.Name is not ("payload" or "provider_token"))
                .Select(f => new { name = f.Name, type = f.Type, required = f.Required }).ToArray();
            if (json)
                Print(new { command, operation.Method, operation.Blocked, flags, fields, invoice });
            else
            {
                output.WriteLine(command + " [--request-file PATH] [--file PART=PATH] " + flags);
                if (operation.Blocked) output.WriteLine("Blocked. The provider omits the InputSticker schema.");
                foreach (var field in fields)
                    output.WriteLine($"  --{field.name.Replace('_', '-')} {field.type}{(field.required ? " required" : "")}");
                if (invoice)
                    output.WriteLine("  --order-id ID --payer ID [--wallet test|live]. The workflow generates payload and supplies provider_token.");
            }
            return;
        }
        if (json) { Print(new { flags, commands = CommandNames() }); return; }
        output.WriteLine(command switch
        {
            "links build" => "links build --type chat|start|invite|miniapp|share|message [--target VALUE] [--value TEXT] [--name NAME] [--mode compact|fullscreen] [--legacy-share]",
            "format preview" => "format preview --style plain|trusted|bold|italic|link|code|short|mention|hashtag|command|task|done|uid|send --text TEXT [--target VALUE]",
            "miniapp validate" => "miniapp validate --input-file PATH",
            "miniapp serve" => "miniapp serve [--url URL] [--live]",
            "updates inbox" => "updates inbox --live. Use 'list', 'reply ID TEXT', or 'back'.",
            "messages compose" => "messages compose --live. List private contacts and compose a direct or broadcast message.",
            "messages recipients" => "messages recipients. List saved private recipients as JSON.",
            "messages send" => "messages send --to ID[,ID]|all --text TEXT --live --confirm",
            "bot file download" => "bot file download --file-id ID --name FILENAME [--directory PATH] --live",
            "bot payment status" or "bot payment reconcile" => command + " --order-id ID",
            "bot raw" => "bot raw --raw --method METHOD [--request-file PATH] [--file PART=PATH]",
            "safir upload" => "safir upload --path FILE --live",
            _ when command.StartsWith("safir ", StringComparison.Ordinal) => command + " --request-file FILE",
            _ => "Bale workbench. API calls run offline by default."
        });
        output.WriteLine(flags);
        if (command == "help")
            foreach (var entry in CommandNames())
                output.WriteLine("  " + entry);
    }

    private sealed class DemoHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = request.RequestUri!.Segments[^1] switch
            {
                "getMe" => """{"id":1,"is_bot":true,"first_name":"Demo","username":"example_bot"}""",
                "getUpdates" => """[{"update_id":0,"message":{"message_id":1,"date":0,"chat":{"id":2,"type":"private"},"text":"سلام"}}]""",
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true,\"result\":" + result + "}", Encoding.UTF8, "application/json")
            });
        }
    }
}
