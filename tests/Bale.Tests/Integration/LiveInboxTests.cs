using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Bale.Cli;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

[Collection("Process environment")]
public sealed class LiveInboxTests
{
    [Fact]
    public async Task MenuReceivesStructuredSenderAndRepliesOnlyToSelectedMessage()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var variables = new Dictionary<string, string>
        {
            ["BALE_INBOX_TEST_BOT_TOKEN"] = "1:inbox-fixture",
            ["BALE_INBOX_TEST_STATE_KEY"] = Convert.ToBase64String(new byte[32]),
            ["BALE_STATE_DIR"] = directory
        };
        var original = variables.Keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
        foreach (var (key, value) in variables)
            Environment.SetEnvironmentVariable(key, value);

        using var input = new OperatorReader();
        input.Commands.Add("2");
        using var output = new OperatorWriter(input);
        var polls = 0;
        var sends = 0;
        var handler = new ApiContractTests.Fake(async request =>
        {
            switch (request.RequestUri!.Segments[^1])
            {
                case "getWebhookInfo":
                    return ApiContractTests.Response("""{"ok":true,"result":{"url":""}}""");
                case "getUpdates":
                    if (Interlocked.Increment(ref polls) > 1)
                        return ApiContractTests.Response("""{"ok":true,"result":[]}""");
                    return ApiContractTests.Response("""
                        {"ok":true,"result":[{"update_id":73,"message":{"message_id":8,"message_thread_id":22,
                        "date":100,"chat":{"id":-149,"type":"group","title":"Test group"},
                        "from":{"id":82,"is_bot":false,"first_name":"مریم","last_name":"Example","username":"fixture",
                        "language_code":"fa","has_topics_enabled":false,"future_flag":true,"phone_number":"+989121234567"},
                        "text":"سلام"}}]}
                        """);
                case "sendMessage":
                    Interlocked.Increment(ref sends);
                    var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
                    Assert.Equal(-149L, body["chat_id"]!.GetValue<long>());
                    Assert.Equal(8L, body["reply_to_message_id"]!.GetValue<long>());
                    Assert.Equal(22L, body["message_thread_id"]!.GetValue<long>());
                    Assert.Equal("سلام مریم", body["text"]!.GetValue<string>());
                    return ApiContractTests.Response("""
                        {"ok":true,"result":{"message_id":9,"date":101,"chat":{"id":-149,"type":"group"}}}
                        """);
                default:
                    throw new InvalidOperationException("Unexpected API operation.");
            }
        });

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var error = new StringWriter();
            using var cli = new Workbench(input, output, error, NullLoggerFactory.Instance, handler);
            Assert.Equal(0, await cli.RunAsync(["menu", "--profile", "inbox-test"], true, timeout.Token));
            Assert.Equal(1, sends);
            Assert.Contains("Message ID unavailable", error.ToString());
            var received = output.Events.Single(e => e["event"]!.GetValue<string>() == "bale.message.received");
            Assert.Equal("سلام", received["text"]!.GetValue<string>());
            Assert.Equal("مریم", received["sender"]!["first_name"]!.GetValue<string>());
            Assert.Equal(82, received["sender"]!["id"]!.GetValue<long>());
            Assert.False(received["sender"]!["has_topics_enabled"]!.GetValue<bool>());
            Assert.True(received["sender"]!["future_flag"]!.GetValue<bool>());
            Assert.Equal("[redacted]", received["sender"]!["phone_number"]!.GetValue<string>());
            Assert.Contains(output.Events, e => e["event"]!.GetValue<string>() == "bale.inbox.recent");
            Assert.Contains(output.Events, e => e["event"]!.GetValue<string>() == "bale.reply.sent");
        }
        finally
        {
            foreach (var (key, value) in original)
                Environment.SetEnvironmentVariable(key, value);
            input.Commands.CompleteAdding();
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class OperatorReader : TextReader
    {
        internal BlockingCollection<string> Commands { get; } = new();
        public override string? ReadLine()
        {
            try { return Commands.Take(); }
            catch (InvalidOperationException) { return null; }
        }
    }

    private sealed class OperatorWriter(OperatorReader input) : StringWriter
    {
        internal List<JsonNode> Events { get; } = [];

        public override void WriteLine(string? value)
        {
            base.WriteLine(value);
            if (value is null || !value.StartsWith('{'))
                return;
            var row = JsonNode.Parse(value)!;
            Events.Add(row);
            if (row["event"]?.GetValue<string>() == "bale.message.received")
            {
                input.Commands.Add("reply 999 ignored");
                input.Commands.Add("list");
                input.Commands.Add("reply 73 سلام مریم");
            }
            else if (row["event"]?.GetValue<string>() == "bale.reply.sent")
            {
                input.Commands.Add("back");
                input.Commands.Add("");
            }
        }
    }
}
