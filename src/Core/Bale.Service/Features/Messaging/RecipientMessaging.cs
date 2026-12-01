using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Client;

namespace Bale.Core;

public sealed record RecipientDelivery(long ChatId, string Status, int? HttpStatus = null, int? ProviderCode = null);

public sealed class RecipientMessaging(BaleClient client)
{
    public static long[] Select(IReadOnlyList<PrivateRecipient> recipients, string selection)
    {
        Validation.Check(recipients.Count > 0, "No private recipients are registered yet.");
        if (selection.Trim().Equals("all", StringComparison.OrdinalIgnoreCase))
            return recipients.Select(recipient => recipient.ChatId).ToArray();

        var available = recipients.Select(recipient => recipient.ChatId).ToHashSet();
        var selected = new HashSet<long>();
        foreach (var value in selection.Split(',', StringSplitOptions.TrimEntries))
        {
            Validation.Check(long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var chatId)
                && available.Contains(chatId), "Select only registered chat IDs from the recipient list.");
            selected.Add(chatId);
        }
        return selected.ToArray();
    }

    public async Task<int> SendAsync(long[] recipients, string message, TimeSpan timeout,
        Action<RecipientDelivery> report, CancellationToken cancellationToken)
    {
        Validation.Check(recipients.Length > 0, "Select at least one recipient.");
        var operation = BaleClient.Find("sendMessage");
        var body = JsonSerializer.SerializeToNode(new SendMessageRequest { ChatId = recipients[0], Text = message },
            BaleClient.Json)!.AsObject();
        BaleClient.Prepare(operation, body, new Dictionary<string, string>());
        var sent = 0;
        var pause = false;
        for (var index = 0; index < recipients.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var chatId = recipients[index];
            if (pause)
            {
                report(new(chatId, "not_attempted"));
                continue;
            }
            if (index > 0)
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            body["chat_id"] = JsonValue.Create(chatId);
            try
            {
                await client.CallAsync(operation, body, null, false, timeout, cancellationToken);
                sent++;
                report(new(chatId, "sent"));
            }
            catch (BaleException ex)
            {
                var status = ex.Kind is "transport" or "timeout" or "protocol" || ex.HttpStatus is >= 500
                    ? "unknown" : "rejected";
                report(new(chatId, status, ex.HttpStatus, ex.ProviderCode));
                pause = status == "unknown" || ex.HttpStatus is 401 or 429 ||
                    ex.ProviderCode is 401 or 429 or >= 500;
            }
        }
        return sent;
    }
}
