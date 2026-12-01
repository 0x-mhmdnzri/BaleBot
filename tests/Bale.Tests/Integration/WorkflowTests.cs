using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

public sealed class WorkflowTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".sqlite");
    private readonly TestTime clock = new();
    private BaleState State => new(path, new byte[32], clock);

    [Fact]
    public void InvoicePreviewPreservesInputAndRejectsMismatchedPayerAndCallerPayload()
    {
        var request = JsonNode.Parse("""{"chat_id":17}""")!.AsObject();
        var preview = PaymentWorkflow.PrepareInvoice(false, "order", 17, request);
        Assert.False(request.ContainsKey("payload"));
        Assert.False(request.ContainsKey("provider_token"));
        Assert.Equal("<generated>", preview["payload"]!.GetValue<string>());
        Assert.Equal("<environment>", preview["provider_token"]!.GetValue<string>());

        Assert.Throws<ValidationException>(() => PaymentWorkflow.PrepareInvoice(false, "order", 25, request));
        request["payload"] = "caller-supplied";
        Assert.Throws<ValidationException>(() => PaymentWorkflow.PrepareInvoice(true, "order", 17, request));
    }

    [Fact]
    public async Task PersistsBatchBeforeNextOffsetAndRetainsUnknownEvent()
    {
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            if (calls++ > 0)
                Assert.Equal(8, body["offset"]!.GetValue<long>());
            else
                Assert.Null(body["offset"]);
            return ApiContractTests.Response("""{"ok":true,"result":[{"update_id":7,"new_event":{"secret":"fixture-inbox-payload-not-for-storage"}}]}""");
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot");
        await new UpdateProcessor(State, client, NullLogger<UpdateProcessor>.Instance).PollOnceAsync(default);
        Assert.Equal(8, State.Offset());
        var entry = State.Claim()!;
        Assert.Equal("unknown", entry.Kind);
        Assert.True(entry.Update.AdditionalFields!.ContainsKey("new_event"));
        Assert.DoesNotContain("fixture-inbox-payload-not-for-storage",
            System.Text.Encoding.UTF8.GetString(System.IO.File.ReadAllBytes(path)));
        State.Finish(entry.Id, true);
        await new UpdateProcessor(State, client, NullLogger<UpdateProcessor>.Instance).PollOnceAsync(default);
        Assert.Null(State.Claim());
    }

    [Fact]
    public void ReclaimsAfterCrashAndPrioritizesPreCheckout()
    {
        var checkout = Query("payload", "id");
        Assert.Equal(2, State.Receive([new() { UpdateId = 2 }, new() { UpdateId = 4, PreCheckoutQuery = checkout }], false));
        Assert.Null(State.Offset());
        Assert.Equal(4, State.Claim()!.Id);
        Assert.Equal(2, State.Claim()!.Id);
        Assert.Null(State.Claim());
        clock.Advance(121);
        State.Recover();
        Assert.Equal(4, State.Claim()!.Id);
    }

    [Fact]
    public async Task ApprovalNeverFulfillsAndVerifiedPaymentSettlesOnce()
    {
        var state = State;
        var order = state.ReserveOrder("order", 1200, 17);
        state.Issuance(order.Id, "issued");
        var checkout = Query(order.Payload, "checkout");
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            calls++;
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            Assert.True(body["ok"]!.GetValue<bool>());
            Assert.EndsWith("/answerPreCheckoutQuery", request.RequestUri!.AbsolutePath);
            return ApiContractTests.Response("""{"ok":true,"result":true}""");
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot");
        var processor = new UpdateProcessor(state, client, NullLogger<UpdateProcessor>.Instance);
        state.Receive([new() { UpdateId = 1, PreCheckoutQuery = checkout },
            new() { UpdateId = 2, PreCheckoutQuery = checkout }], false);
        await processor.ProcessEntryAsync(state.Claim()!, default);
        await processor.ProcessEntryAsync(state.Claim()!, default);
        Assert.Equal(1, calls);
        Assert.Equal("approved", State.LoadOrder(order.Id)!.State);
        Assert.Equal(0, State.Fulfill());
        var payment = new SuccessfulPayment
        {
            Currency = "IRR", TotalAmount = 1200, InvoicePayload = order.Payload,
            TelegramPaymentChargeId = "checkout", ProviderPaymentChargeId = "wallet-charge"
        };
        Assert.False(state.Settle(payment with { TotalAmount = 1 }, 17));
        Assert.False(state.Settle(payment with { Currency = "USD" }, 17));
        Assert.False(state.Settle(payment, 999));
        Assert.True(state.Settle(payment, 17));
        Assert.True(State.Settle(payment, 17));
        Assert.Equal(1, State.Fulfill());
        Assert.Equal(0, state.Fulfill());
        Assert.Equal("fulfilled", state.LoadOrder(order.Id)!.State);
        Assert.False(state.Settle(payment with { ProviderPaymentChargeId = "another-charge" }, 17));
    }

    [Theory]
    [InlineData("pending", "approved", false)]
    [InlineData("failed", "failed", false)]
    [InlineData("rejected", "rejected", false)]
    [InlineData("paid", "fulfilled", true)]
    public void ReconcilesDocumentedStatuses(string status, string final, bool fulfilled)
    {
        var state = State;
        var order = state.ReserveOrder("a", 1200, 17);
        Assert.True(state.PrepareCheckout(Query(order.Payload, "checkout")));
        state.MarkApproved("checkout");
        var transaction = new Transaction { Id = "checkout", UserId = 17, Amount = 1200, CreatedAt = 0, Status = status };
        Assert.False(state.Reconcile(order.Id, transaction with { Id = "incorrect" }));
        Assert.True(state.Reconcile(order.Id, transaction));
        Assert.Equal(fulfilled ? 1 : 0, state.Fulfill());
        Assert.Equal(final, state.LoadOrder(order.Id)!.State);
    }

    [Fact]
    public async Task TestInvoiceUsesOpaquePayloadAndRefusesAmbiguousReissue()
    {
        var state = State;
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            calls++;
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            var stored = state.LoadOrder("order")!;
            Assert.Equal(PaymentWorkflow.TestToken, body["provider_token"]!.GetValue<string>());
            Assert.Equal(stored.Payload, body["payload"]!.GetValue<string>());
            Assert.Equal(48, stored.Payload.Length);
            throw new HttpRequestException("Simulated connection loss after provider submission");
        }));
        var flow = new PaymentWorkflow(state, new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot"));
        var body = JsonNode.Parse(
            """{"chat_id":17,"title":"Test","description":"Example","prices":[{"label":"Item","amount":42}]}""")!.AsObject();
        await Assert.ThrowsAsync<BaleException>(() =>
            flow.IssueAsync(false, "order", 17, body, PaymentWorkflow.TestToken, TimeSpan.FromSeconds(4), default));
        Assert.Equal("unknown", state.LoadOrder("order")!.State);
        await Assert.ThrowsAsync<ValidationException>(() =>
            flow.IssueAsync(false, "order", 17, body, PaymentWorkflow.TestToken, TimeSpan.FromSeconds(4), default));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task StaleCheckoutIsDiscardedWithoutSending()
    {
        var state = State;
        var order = state.ReserveOrder("order", 1200, 17);
        state.Receive([new() { UpdateId = 12, PreCheckoutQuery = Query(order.Payload, "late") }], false);
        using var http = new HttpClient(new ApiContractTests.Fake(_ => throw new InvalidOperationException("Late checkout must not send")));
        var worker = new UpdateProcessor(state, new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot"),
            NullLogger<UpdateProcessor>.Instance);
        clock.Advance(10);
        await worker.ProcessEntryAsync(state.Claim()!, default);
        Assert.Null(state.LoadOrder(order.Id)!.CheckoutId);
        Assert.Null(state.Claim());
    }

    [Fact]
    public async Task SettlementArrivingBeforeCheckoutIsRetried()
    {
        var state = State;
        var order = state.ReserveOrder("order", 1200, 17);
        var payment = new SuccessfulPayment
        {
            InvoicePayload = order.Payload, Currency = "IRR", TotalAmount = 1200,
            TelegramPaymentChargeId = "checkout", ProviderPaymentChargeId = "charge"
        };
        var message = new Message
        {
            MessageId = 1, Date = 0, Chat = new() { Id = 17, Type = "private" },
            From = Query(order.Payload, "checkout").From, SuccessfulPayment = payment
        };
        using var http = new HttpClient(new ApiContractTests.Fake(_ => Task.FromResult(
            ApiContractTests.Response("""{"ok":true,"result":true}"""))));
        var worker = new UpdateProcessor(state, new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot"),
            NullLogger<UpdateProcessor>.Instance);
        state.Receive([new() { UpdateId = 20, Message = message }], false);
        await worker.ProcessEntryAsync(state.Claim()!, default);
        Assert.Equal("created", state.LoadOrder(order.Id)!.State);
        state.Receive([new() { UpdateId = 19, PreCheckoutQuery = Query(order.Payload, "checkout") }], false);
        await worker.ProcessEntryAsync(state.Claim()!, default);
        clock.Advance(2);
        await worker.ProcessEntryAsync(state.Claim()!, default);
        Assert.Equal("fulfilled", state.LoadOrder(order.Id)!.State);
    }

    private static PreCheckoutQuery Query(string payload, string id) => new()
    {
        Id = id, Currency = "IRR", TotalAmount = 1200, InvoicePayload = payload,
        From = new() { Id = 17, FirstName = "Test", IsBot = false }
    };

    public void Dispose()
    {
        System.IO.File.Delete(path);
        System.IO.File.Delete(path + "-shm");
        System.IO.File.Delete(path + "-wal");
    }

    private sealed class TestTime : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(10000);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(long seconds) => now = now.AddSeconds(seconds);
    }
}
