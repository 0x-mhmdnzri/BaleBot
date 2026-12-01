using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Client;
using Bale.Core;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private async Task<int> RunDownloadAsync(Arguments options, Globals globals, BaleSettings settings,
        CancellationToken cancellationToken)
    {
        var fileId = options.Need("file-id");
        var filename = options.Need("name");
        var folder = options.Take("directory") ?? "downloads";
        options.Complete();
        BaleClient.ValidateDownloadName(filename);
        if (!RequireLive(globals, "download"))
            return 0;
        await CreateClient(settings).DownloadAsync(fileId, folder, filename, cancellationToken);
        Print(new { downloaded = true });
        return 0;
    }

    private async Task<int> BotAsync(Operation operation, string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        var business = command.StartsWith("business ", StringComparison.Ordinal);
        var (body, files) = await ReadBotRequestAsync(operation, options, cancellationToken);
        if (operation.Method == "setWebhook" && body["url"]?.GetValue<string>() == "" && globals.ExecuteLive)
            Confirm(globals);

        var invoice = operation.Method is "sendInvoice" or "createInvoiceLink";
        var order = invoice ? options.Need("order-id") : null;
        var payer = invoice ? Positive(options.Need("payer"), "payer") : 0;
        var wallet = invoice ? options.Take("wallet") ?? "test" : "test";
        Validation.Check(wallet is "test" or "live", "Wallet must be test or live.");
        options.Complete();
        var link = operation.Method == "createInvoiceLink";
        if (invoice)
        {
            Validation.Check(wallet != "live" || globals.Profile != "default", "A real wallet requires a named profile.");
            Validation.Check(wallet != "test" || settings.ProviderToken is null, "Use a separate test profile without a live provider token.");
        }
        var preview = invoice ? PaymentWorkflow.PrepareInvoice(link, order!, payer, body) : (JsonObject)body.DeepClone();
        BaleClient.Prepare(operation, preview, files, business);
        if (!globals.ExecuteLive)
        {
            Print(new { mode = globals.PreviewMode, settings.Profile, operation = operation.Method,
                surface = business ? "business" : "bot", fields = preview.Select(p => p.Key), attachments = files.Keys });
            return 0;
        }
        if (operation.Confirm || operation.Method == "getUpdates" && body["offset"]?.GetValue<long>() < 0)
            Confirm(globals);
        if (!operation.ReadOnly)
            error.WriteLine($"Profile {settings.Profile}, operation {operation.Method}. Target {TargetHint(preview["chat_id"])}.");
        var client = CreateClient(settings);
        JsonElement response;
        if (invoice)
        {
            var token = wallet == "test" ? PaymentWorkflow.TestToken : settings.ProviderToken ??
                throw new ConfigurationException("Configure the wallet provider token for this live profile.");
            Validation.Check(wallet != "live" || token != PaymentWorkflow.TestToken, "Use the test profile with the wallet test token.");
            response = await new PaymentWorkflow(settings.OpenState(), client).IssueAsync(link,
                order!, payer, body, token, globals.Timeout, cancellationToken);
        }
        else
            response = await client.CallAsync(operation, body, files, business, globals.Timeout, cancellationToken);
        Print(Redact(JsonNode.Parse(response.GetRawText()), settings));
        return 0;
    }

    private static async Task<(JsonObject Body, Dictionary<string, string> Files)> ReadBotRequestAsync(
        Operation operation, Arguments options, CancellationToken cancellationToken)
    {
        var body = options.Take("request-file") is string path
            ? Parse(await ReadInputAsync(path, 1_048_576, cancellationToken)) as JsonObject
                ?? throw new ValidationException("Request file must contain a JSON object.") : new();
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var upload in options.Many("file"))
        {
            var pair = upload.Split('=', 2);
            Validation.Check(pair.Length == 2 && files.TryAdd(pair[0], pair[1]), "Use --file PART=PATH with unique names.");
        }
        foreach (var field in operation.Fields)
        {
            var aliased = field.Name == "chat_id" ? options.Take("chat") : null;
            var canonical = options.Take(field.Name.Replace('_', '-'));
            Validation.Check(aliased is null || canonical is null, "Duplicate field option.");
            if ((aliased ?? canonical) is not string value)
                continue;
            Validation.Check(field.Name != "provider_token" && !body.ContainsKey(field.Name), "Field is reserved or supplied twice.");
            body[field.Name] = Scalar(value, field.Type);
        }
        if (operation.Method == "setWebhook" && body["url"] is null &&
            Environment.GetEnvironmentVariable("BALE_WEBHOOK_URL") is string webhook)
            body["url"] = webhook;
        return (body, files);
    }

    private async Task<int> RunPaymentCommandAsync(string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "bot payment status":
            case "bot payment reconcile":
                var order = options.Need("order-id");
                options.Complete();
                if (command.EndsWith("status", StringComparison.Ordinal))
                {
                    if (globals.DryRun) { Print(new { mode = "dry-run", operation = "payment status" }); return 0; }
                    var status = settings.OpenState().LoadOrder(order) ?? throw new ValidationException("Order does not exist.");
                    Print(new { status.State, status.Amount, status.ExpiresAt });
                }
                else
                {
                    if (!RequireLive(globals, "reconcile")) return 0;
                    Confirm(globals);
                    var reconciled = await new PaymentWorkflow(settings.OpenState(), CreateClient(settings)).ReconcileAsync(order, cancellationToken);
                    Print(new { state = reconciled });
                }
                return 0;
            default:
                throw new ValidationException("Unknown command. Run help for the command list.");
        }
    }
}
