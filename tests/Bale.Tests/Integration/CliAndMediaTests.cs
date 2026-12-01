using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Cli;
using Bale.Client;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

public sealed class CliAndMediaTests
{
    [Fact]
    public async Task MenuAndHelpReachEveryOperation()
    {
        var output = new StringWriter();
        using var cli = new Workbench(new StringReader("1\n11\n\n\n"), output, TextWriter.Null,
            NullLoggerFactory.Instance, new ApiContractTests.Fake(_ => throw new InvalidOperationException()));
        Assert.Equal(0, await cli.RunAsync([], true, default));
        Assert.Contains("Live inbox and replies", output.ToString());
        foreach (var endpoint in Catalog.Bot)
            Assert.Contains("bot " + endpoint.Command, output.ToString());
        Assert.Contains("offline-demo", output.ToString());
        Assert.Contains("سلام", output.ToString());
        output.GetStringBuilder().Clear();
        Assert.Equal(0, await cli.RunAsync(["bot", "message", "send", "--help", "--json"], false, default));
        Assert.Equal("sendMessage", JsonNode.Parse(output.ToString())!["Method"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("bot message send --chat 17 --text greeting --dry-run --live --json", 0)]
    [InlineData("bot message send --text greeting --dry-run", 2)]
    [InlineData("bot message send --chat 17 --text greeting --parse-mode Markdown", 2)]
    [InlineData("bot webhook delete --live", 2)]
    [InlineData("bot raw --method getMe", 2)]
    [InlineData("bot raw --raw --method getMe --dry-run", 0)]
    [InlineData("bot me --profile no-credential-test --live", 3)]
    public async Task ScriptableExitCodesAndNetworkGuards(string args, int expected)
    {
        using var cli = new Workbench(TextReader.Null, TextWriter.Null, TextWriter.Null, NullLoggerFactory.Instance,
            new ApiContractTests.Fake(_ => throw new InvalidOperationException("Unexpected network call")));
        Assert.Equal(expected, await cli.RunAsync(args.Split(' '), false, default));
    }

    [Fact]
    public async Task CancellationUsesScriptExitCode()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        using var cli = new Workbench(TextReader.Null, TextWriter.Null, TextWriter.Null, NullLoggerFactory.Instance);
        Assert.Equal(130, await cli.RunAsync(["demo"], false, cancel.Token));
    }

    [Fact]
    public async Task AcceptsTypedMixedAlbumAndStreamsNamedAttachment()
    {
        var local = Path.GetTempFileName();
        await System.IO.File.WriteAllBytesAsync(local, [1, 2, 3]);
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            var parts = Assert.IsType<MultipartFormDataContent>(request.Content).ToDictionary(
                item => item.Headers.ContentDisposition!.Name!.Trim('"'));
            Assert.Equal("photo", JsonNode.Parse(await parts["media"].ReadAsStringAsync())![0]!["type"]!.GetValue<string>());
            Assert.Equal("attach://photo_file", JsonNode.Parse(await parts["media"].ReadAsStringAsync())![0]!["media"]!.GetValue<string>());
            Assert.Equal(new byte[] { 1, 2, 3 }, await parts["photo_file"].ReadAsByteArrayAsync());
            Assert.Equal("9007199254740993", await parts["chat_id"].ReadAsStringAsync());
            return ApiContractTests.Response("""{"ok":true,"result":[]}""");
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:fixture");
        try
        {
            Assert.Empty(await client.SendMediaGroupAsync(new()
            {
                ChatId = 9007199254740993,
                Media = [new InputMediaPhoto { Type = "photo", Media = "attach://photo_file" },
                    new InputMediaVideo { Type = "video", Media = "https://example.test/video.mp4", Width = 0 }]
            }, default, new Dictionary<string, string> { ["photo_file"] = local }));
        }
        finally { System.IO.File.Delete(local); }
    }

    [Fact]
    public async Task BusinessRejectsRemoteMediaAndKeepsStringIdentifiers()
    {
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            calls++;
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
            Assert.Equal("17", body["chat_id"]!.GetValue<string>());
            return ApiContractTests.Response("""{"ok":true,"result":{"message_id":0,"date":0,"chat":{"id":17,"type":"private"}}}""");
        }));
        var client = new BaleBusinessClient(new BaleClient(http, NullLogger<BaleClient>.Instance, null, "2:business"));
        var body = new SendPhotoRequest { ChatId = "17", Photo = "https://example.test/media.jpg" };
        await Assert.ThrowsAsync<ValidationException>(() => client.SendPhotoAsync(body, default));
        Assert.Equal(0, calls);
        Assert.Equal(0, (await client.SendPhotoAsync(body with { Photo = "file_id" }, default)).MessageId);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task DownloadsOnOfficialOriginAndRejectsTraversalAndOverwrite()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(request =>
        {
            calls++;
            if (request.Method == HttpMethod.Post)
                return Task.FromResult(ApiContractTests.Response(
                    """{"ok":true,"result":{"file_id":"f","file_unique_id":"u","file_path":"docs/a.txt"}}"""));
            Assert.Equal("https://tapi.bale.ai/file/bot1:fixture/docs/a.txt", request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent("test") });
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:fixture");
        try
        {
            await Assert.ThrowsAsync<ValidationException>(() => client.DownloadAsync("f", directory, "../escape", default));
            Assert.Equal(0, calls);
            await client.DownloadAsync("f", directory, "sample.txt", default);
            await Assert.ThrowsAsync<IOException>(() => client.DownloadAsync("f", directory, "sample.txt", default));
            Assert.Single(Directory.GetFiles(directory));
            Assert.Equal("test", await System.IO.File.ReadAllTextAsync(Path.Combine(directory, "sample.txt")));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                foreach (var file in Directory.GetFiles(directory))
                    System.IO.File.Delete(file);
                Directory.Delete(directory);
            }
        }
    }

    [Fact]
    public async Task IdempotentReadRetriesRateLimitAndPreservesUnknownFields()
    {
        var calls = 0;
        using var http = new HttpClient(new ApiContractTests.Fake(_ => Task.FromResult(++calls == 1
            ? ApiContractTests.Response("""{"ok":false,"parameters":{"retry_after":0}}""", 429)
            : ApiContractTests.Response("""{"ok":true,"result":{"id":1,"is_bot":true,"first_name":"Demo","extra":"data"}}"""))));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:fixture");
        Assert.Equal("data", (await client.GetMeAsync(default)).AdditionalFields!["extra"].GetString());
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task AmbiguousMutationTimeoutIsNotRetriedAndCallerCanCancel()
    {
        using var handler = new DelayedHandler();
        using var http = new HttpClient(handler);
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:fixture");
        var operation = BaleClient.Find("deleteWebhook");
        var error = await Assert.ThrowsAsync<BaleException>(() =>
            client.CallAsync(operation, new(), null, false, TimeSpan.FromMilliseconds(20), default));
        Assert.Equal("timeout", error.Kind);
        Assert.Equal(1, handler.Attempts);
        using var cancel = new CancellationTokenSource(20);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.CallAsync(operation, new(), null, false, TimeSpan.FromSeconds(3), cancel.Token));
    }

    private sealed class DelayedHandler : HttpMessageHandler
    {
        internal int Attempts { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Attempts++;
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException();
        }
    }

    [Fact]
    public void TypedKeyboardAndUnusualNamesRoundTrip()
    {
        var request = new SendMessageRequest
        {
            ChatId = "@chat", Text = "سلام",
            ReplyMarkup = new ReplyKeyboardMarkup { Keyboard = [["plain", new KeyboardButton { Text = "contact", RequestContact = false }]] }
        };
        var body = JsonSerializer.SerializeToNode(request, BaleClient.Json)!;
        Assert.Equal("@chat", body["chat_id"]!.GetValue<string>());
        Assert.Equal("plain", body["reply_markup"]!["keyboard"]![0]![0]!.GetValue<string>());
        Assert.False(body["reply_markup"]!["keyboard"]![0]![1]!["request_contact"]!.GetValue<bool>());
        var transaction = JsonSerializer.Deserialize<Transaction>(
            """{"id":"x","status":"unknown-status","userID":9007199254740993,"amount":0,"createdAt":0,"unknown":true}""", BaleClient.Json)!;
        Assert.Equal(9007199254740993, transaction.UserId);
        Assert.Equal(0, transaction.CreatedAt);
        Assert.True(transaction.AdditionalFields!["unknown"].GetBoolean());
    }
}
