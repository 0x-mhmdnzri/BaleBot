using System.Text.Json;
using System.Diagnostics.Metrics;
using System.Text.Json.Nodes;
using Bale.Client;

namespace Bale.Core;

public sealed class PaymentWorkflow(BaleState state, BaleClient client)
{
    public const string TestToken = "WALLET-TEST-1111111111111111";
    private static readonly Meter Meter = new("Bale.Core.Payments");
    private static readonly Counter<long> ReconciliationMismatch = Meter.CreateCounter<long>("bale.payments.reconciliation_mismatch");

    public static JsonObject PrepareInvoice(bool link, string orderId, long payer, JsonObject request)
    {
        Validation.Check(!request.ContainsKey("provider_token") && !request.ContainsKey("payload"),
            "The workflow sets payment credentials and allocates an opaque payload.");
        Validation.Check(orderId.Length is > 0 and <= 128, "Order ID must have 1–128 characters.");
        if (!link)
            Validation.Check(long.TryParse(request["chat_id"]?.ToString(), out var target) && target == payer,
                "Workflow invoices require the intended payer's private chat.");

        var body = (JsonObject)request.DeepClone();
        body["provider_token"] = "<environment>";
        body["payload"] = "<generated>";
        return body;
    }

    public async Task<JsonElement> IssueAsync(bool link, string orderId, long payer, JsonObject request,
        string providerToken, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var operation = BaleClient.Find(link ? "createInvoiceLink" : "sendInvoice");
        var body = PrepareInvoice(link, orderId, payer, request);
        body["provider_token"] = providerToken;
        BaleClient.Prepare(operation, body, new Dictionary<string, string>());

        var order = state.ReserveOrder(orderId, Validation.Amount(body["prices"]!), payer);
        body["payload"] = order.Payload;
        try
        {
            var result = await client.CallAsync(operation, body, null, false, timeout, cancellationToken);
            state.Issuance(order.Id, "issued", link ? result.GetString() : null);
            return result;
        }
        catch (BaleException ex)
        {
            state.Issuance(order.Id, ex.Kind == "provider" || ex.HttpStatus is >= 400 and < 500 and not 429
                ? "failed" : "unknown");
            throw;
        }
        catch (OperationCanceledException)
        {
            state.Issuance(order.Id, "unknown");
            throw;
        }
    }

    public async Task<string> ReconcileAsync(string orderId, CancellationToken cancellationToken)
    {
        var order = state.LoadOrder(orderId) ?? throw new ValidationException("Order does not exist.");
        var id = order.CheckoutId ?? throw new ValidationException("No checkout transaction is recorded for this order.");
        var transaction = await client.InquireTransactionAsync(new() { TransactionId = id }, cancellationToken);
        if (!state.Reconcile(orderId, transaction))
        {
            ReconciliationMismatch.Add(1);
            throw new BaleException("reconciliation", "Transaction does not match the stored order.");
        }
        state.Fulfill();
        return state.LoadOrder(orderId)!.State;
    }
}
