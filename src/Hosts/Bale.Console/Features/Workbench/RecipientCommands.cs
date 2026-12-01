using System.Text.Json;
using Bale.Client;
using Bale.Core;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private void PrintRecipients(IReadOnlyList<PrivateRecipient> recipients, BaleSettings settings)
    {
        Print(Redact(JsonSerializer.SerializeToNode(new
        {
            @event = "bale.recipients.list",
            count = recipients.Count,
            recipients = recipients.Select(recipient => new
            {
                chat_id = recipient.ChatId,
                name = recipient.Name,
                username = recipient.Username,
                phone_hint = recipient.PhoneHint,
                last_seen_unix = recipient.LastSeen
            })
        }, BaleClient.Json), settings));
    }

    private async Task<int> ComposeMessageAsync(BaleSettings settings, Globals options, CancellationToken cancellationToken)
    {
        var recipients = settings.OpenState().PrivateRecipients();
        PrintRecipients(recipients, settings);
        if (recipients.Count == 0)
        {
            output.WriteLine("No private contacts yet. Collect incoming updates through the live inbox or webhook first.");
            return 0;
        }

        var mode = await ChooseAsync("Choose recipients. Enter returns.",
            ["One contact", "Selected contacts", "All contacts"], cancellationToken);
        if (mode < 0)
            return 0;

        long[] targets;
        if (mode == 2)
            targets = RecipientMessaging.Select(recipients, "all");
        else
        {
            output.WriteLine(mode == 0 ? "Enter one chat_id. Enter returns." : "Enter chat IDs separated by commas. Enter returns.");
            var selection = await ReadOperatorLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(selection))
                return 0;
            Validation.Check(!selection.Trim().Equals("all", StringComparison.OrdinalIgnoreCase), "Choose the All contacts option first.");
            targets = RecipientMessaging.Select(recipients, selection);
            Validation.Check(mode == 0 ? targets.Length == 1 : targets.Length >= 2,
                mode == 0 ? "Select one contact." : "Select two or more distinct contacts.");
        }

        output.WriteLine("Enter the message. An empty line cancels.");
        var message = await ReadOperatorLineAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(message))
            return 0;

        Print(new { @event = "bale.message.preview", profile = settings.Profile, count = targets.Length, chat_ids = targets });
        output.WriteLine("Type SEND to confirm.");
        if (!string.Equals(await ReadOperatorLineAsync(cancellationToken), "SEND", StringComparison.Ordinal))
            return 0;
        return await SendToRecipientsAsync(settings, options.Timeout, targets, message, cancellationToken);
    }

    private async Task<int> SendToRecipientsAsync(BaleSettings settings, TimeSpan timeout, long[] targets, string message,
        CancellationToken cancellationToken)
    {
        var client = CreateClient(settings);
        var outcome = "";
        var sent = await new RecipientMessaging(client).SendAsync(targets, message, timeout, delivery =>
        {
            outcome = delivery.Status;
            Print(new { @event = "bale.message.delivery", chat_id = delivery.ChatId, status = delivery.Status,
                http_status = delivery.HttpStatus, provider_code = delivery.ProviderCode });
        }, cancellationToken);
        Print(new { @event = "bale.message.summary", sent, total = targets.Length });
        if (sent == targets.Length)
            return 0;
        return targets.Length > 1 ? 6 : outcome == "unknown" ? 5 : 4;
    }

    private async Task<int> RunRecipientCommandAsync(string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "messages recipients":
                options.Complete();
                PrintRecipients(settings.OpenState().PrivateRecipients(), settings);
                return 0;
            case "messages compose":
                options.Complete();
                if (!RequireLive(globals, "compose message")) return 0;
                return await ComposeMessageAsync(settings, globals, cancellationToken);
            case "messages send":
                var destinations = options.Need("to");
                var messageText = options.Need("text");
                options.Complete();
                if (!RequireLive(globals, "send to recipients")) return 0;
                Confirm(globals);
                var recipients = RecipientMessaging.Select(settings.OpenState().PrivateRecipients(), destinations);
                return await SendToRecipientsAsync(settings, globals.Timeout, recipients, messageText, cancellationToken);
            default:
                throw new ValidationException("Unknown command. Run help for the command list.");
        }
    }
}
