using System.Text.Json.Nodes;
using Bale.Cli;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

[Collection("Process environment")]
public sealed class RecipientMessagingTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly byte[] key = new byte[32];

    [Fact]
    public void DirectoryPersistsPrivateRecipientsAndMasksOnlySelfSharedPhone()
    {
        var path = Path.Combine(directory, "recipients.db");
        var state = new BaleState(path, key, TimeProvider.System);
        state.Receive([Incoming(1, 21, "Initial"), Incoming(2, 34, "Second", owner: 21),
            Incoming(3, -100, "Group", chatType: "group"), Incoming(4, 55, "Bot", isBot: true)], false);
        state.Receive([Incoming(5, 21, "Contact sent", owner: 21), Incoming(6, 21, "Latest")], true);
        Assert.Equal(0, state.Receive([Incoming(6, 21, "Duplicate")], false));
        state.Receive([Incoming(7, 21, "Older", date: 2), Incoming(8, 77, "Edited") with
        {
            Message = null,
            EditedMessage = Incoming(8, 77, "Edited").Message
        }], false);

        var contacts = new BaleState(path, key, TimeProvider.System).PrivateRecipients();
        Assert.Equal([21L, 34L], contacts.Select(c => c.ChatId));
        Assert.Equal("Latest", contacts[0].Name);
        Assert.Equal("****4567", contacts[0].PhoneHint);
        Assert.Null(contacts[1].PhoneHint);
    }

    [Theory]
    [InlineData("3\n1\n21\nسلام\nSEND\n\n", 21L)]
    [InlineData("3\n2\n21,21,76\nسلام\nSEND\n\n", 21L, 76L)]
    [InlineData("3\n3\nسلام\nSEND\n\n", 76L, 34L, 21L)]
    [InlineData("3\n3\nسلام\nno\n\n")]
    [InlineData("3\n1\n420\n\n")]
    public async Task MenuSendsToExactlyTheConfirmedRecipients(string input, params long[] expected)
    {
        const string profile = "recipients-test";
        var variables = new Dictionary<string, string>
        {
            ["BALE_RECIPIENTS_TEST_BOT_TOKEN"] = "1:recipient-fixture",
            ["BALE_RECIPIENTS_TEST_STATE_KEY"] = Convert.ToBase64String(key),
            ["BALE_STATE_DIR"] = directory
        };
        var previous = variables.Keys.ToDictionary(name => name, Environment.GetEnvironmentVariable);
        foreach (var (name, value) in variables)
            Environment.SetEnvironmentVariable(name, value);

        try
        {
            BaleSettings.FromEnvironment(profile).OpenState().Receive(
                [Incoming(1, 21, "Test one", owner: 21), Incoming(2, 34, "Test two"), Incoming(3, 76, "Test three")], true);
            var actual = new List<long>();
            using var output = new StringWriter();
            using var cli = new Workbench(new StringReader(input), output, TextWriter.Null,
                NullLoggerFactory.Instance, new ApiContractTests.Fake(async request =>
                {
                    Assert.EndsWith("/sendMessage", request.RequestUri!.AbsolutePath);
                    var payload = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
                    var id = payload["chat_id"]!.GetValue<long>();
                    actual.Add(id);
                    Assert.Equal("سلام", payload["text"]!.GetValue<string>());
                    Assert.False(payload.AsObject().ContainsKey("reply_to_message_id"));
                    return ApiContractTests.Response($$$$"""
                        {"ok":true,"result":{"message_id":19,"date":100,"chat":{"id":{{{{id}}}},"type":"private"}}}
                        """);
                }));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            Assert.Equal(0, await cli.RunAsync(["menu", "--profile", profile], true, timeout.Token));
            Assert.Equal(expected, actual);
            Assert.Contains("bale.recipients.list", output.ToString());
            Assert.Contains("****4567", output.ToString());
            Assert.DoesNotContain("989121234567", output.ToString());
        }
        finally
        {
            foreach (var (name, value) in previous)
                Environment.SetEnvironmentVariable(name, value);
        }
    }

    [Fact]
    public async Task BroadcastStopsOnRateLimitAndDisclosesUnattemptedTargets()
    {
        var attempts = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(_ =>
        {
            attempts++;
            return Task.FromResult(ApiContractTests.Response("""{"ok":false,"error_code":429}""", 429));
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:recipient-fixture");
        var deliveries = new List<RecipientDelivery>();
        var sent = await new RecipientMessaging(client).SendAsync([21L, 34L], "Fixture", TimeSpan.FromSeconds(3),
            deliveries.Add, default);
        Assert.Equal(0, sent);
        Assert.Equal(1, attempts);
        Assert.Equal(["rejected", "not_attempted"], deliveries.Select(d => d.Status));
    }

    private static Update Incoming(long updateId, long chatId, string name, long? owner = null, long? date = null,
        string chatType = "private", bool isBot = false) => new()
    {
        UpdateId = updateId,
        Message = new()
        {
            MessageId = updateId,
            Date = date ?? updateId,
            Chat = new() { Id = chatId, Type = chatType },
            From = new() { Id = chatId, FirstName = name, IsBot = isBot },
            Contact = owner is not null ? new() { FirstName = name, PhoneNumber = "989121234567", UserId = owner } : null
        }
    };

    public void Dispose()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}
