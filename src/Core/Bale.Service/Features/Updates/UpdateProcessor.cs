using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Client;
using Microsoft.Extensions.Logging;

namespace Bale.Core;

public interface IUpdateHandler
{
    Task HandleAsync(Update update, string kind, CancellationToken cancellationToken);
}

public sealed class UpdateProcessor(BaleState state, BaleClient client, ILogger<UpdateProcessor> log,
    IUpdateHandler? handler = null)
{
    public async Task ListenAsync(string leasePath, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(leasePath))!);
        await using var lease = new FileStream(leasePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var webhook = await client.GetWebhookInfoAsync(cancellationToken);
        Validation.Check(string.IsNullOrEmpty(webhook.Url), "Polling requires an inactive webhook. Disable it explicitly first.");
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var polling = PollAsync(lifetime.Token);
        var processing = ProcessAsync(lifetime.Token);
        try { await await Task.WhenAny(polling, processing); }
        finally
        {
            await lifetime.CancelAsync();
            try { await Task.WhenAll(polling, processing); }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        }
    }

    public async Task PollOnceAsync(CancellationToken cancellationToken)
    {
        var updates = await client.GetUpdatesAsync(new() { Offset = state.Offset(), Limit = 100, Timeout = 3 }, cancellationToken);
        var received = state.Receive(updates, true);
        if (updates.Length > 0)
            log.LogInformation("Received {Stored} new and {Duplicate} duplicate updates.", received, updates.Length - received);
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try { await PollOnceAsync(cancellationToken); }
            catch (BaleException ex) when (ex.Kind is "transport" or "timeout" || ex.HttpStatus is 429 or >= 500)
            {
                log.LogWarning("Polling paused after {Kind}.", ex.Kind);
                await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(ex.RetryAfter ?? 2, 1, 120)), cancellationToken);
            }
            await Task.Delay(250, cancellationToken);
        }
    }

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        var cleanupAt = 0L;
        while (!cancellationToken.IsCancellationRequested)
        {
            state.Recover();
            if (state.Now >= cleanupAt)
            {
                state.Prune();
                cleanupAt = state.Now + 300;
            }
            var entry = state.Claim();
            if (entry is null)
            {
                state.Fulfill();
                await Task.Delay(250, cancellationToken);
                continue;
            }
            await ProcessEntryAsync(entry, cancellationToken);
        }
    }

    public async Task ProcessEntryAsync(InboxEntry entry, CancellationToken cancellationToken)
    {
        try
        {
            if (entry.Update.PreCheckoutQuery is { } query)
            {
                if (state.Now - entry.ReceivedAt < 8 && state.PrepareCheckout(query) is bool approved)
                {
                    var response = await client.CallAsync(BaleClient.Find("answerPreCheckoutQuery"), new JsonObject
                    {
                        ["pre_checkout_query_id"] = query.Id, ["ok"] = approved,
                        ["error_message"] = approved ? null : "پرداخت با سفارش مطابقت ندارد."
                    }, null, false, TimeSpan.FromSeconds(Math.Max(1, 8 - (state.Now - entry.ReceivedAt))), cancellationToken);
                    if (approved && response.GetBoolean())
                        state.MarkApproved(query.Id);
                }
            }
            else if (entry.Update.Message is { SuccessfulPayment: { } payment } message)
            {
                if (!state.Settle(payment, message.From?.Id))
                {
                    if (state.CanDeferSettlement(payment, message.From?.Id))
                    {
                        state.Finish(entry.Id, false);
                        return;
                    }
                    log.LogWarning("Payment event could not be matched to an approved order.");
                }
                state.Fulfill();
            }
            else if (entry.Update.Message is { Contact: { } contact } sender)
            {
                var bound = contact.UserId is long owner && sender.From?.Id == owner;
                log.LogInformation("Contact sender binding {Verified}.", bound);
            }
            if (handler is not null && entry.Kind != "pre_checkout")
                await handler.HandleAsync(entry.Update, entry.Kind, cancellationToken);
            log.LogInformation("Dispatched update kind {Kind}.", entry.Kind);
            state.Finish(entry.Id, true);
        }
        catch (BaleException ex) when (entry.Kind == "pre_checkout")
        {
            log.LogWarning("Checkout response outcome {Outcome}. Reconcile before issuing another invoice.", ex.Kind);
            state.Finish(entry.Id, true);
        }
        catch (Exception ex) when (ex is IOException or BaleException)
        {
            log.LogWarning("Update handling failed for {Kind}.", entry.Kind);
            state.Finish(entry.Id, false);
        }
    }
}
