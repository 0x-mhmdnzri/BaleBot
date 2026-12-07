using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bale.Client;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

public sealed class ApiContractTests
{
    private static readonly JsonArray Cases = JsonNode.Parse(System.IO.File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "bot-contracts.json")))!.AsArray();

    public static IEnumerable<object[]> Methods => Cases.Select(x => new object[] { x!["method"]!.GetValue<string>() });
    public static IEnumerable<object[]> Business => new[] { "getMe", "sendMessage", "forwardMessage", "sendPhoto",
        "sendVideo", "sendAudio", "sendDocument" }.Select(x => new object[] { x });

    [Fact]
    public void InventoryMatches()
    {
        Assert.Equal(Methods.Select(x => (string)x[0]).Order(), Catalog.Bot.Select(x => x.Method).Order());
        Assert.Equal(Business.Select(x => (string)x[0]).Order(), Catalog.Business.Order());
    }

    [Theory]
    [MemberData(nameof(Methods))]
    public Task BotContract(string method) => Verify(method, false);

    [Theory]
    [MemberData(nameof(Business))]
    public Task BusinessContract(string method) => Verify(method, true);

    private static async Task Verify(string method, bool business)
    {
        var fixture = Cases.Single(x => x!["method"]!.GetValue<string>() == method)!;
        var body = fixture["body"]!.AsObject();
        var expected = fixture["result"]!.ToJsonString();
        var part = fixture["part"]?.GetValue<string>();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");
        var calls = 0;
        using var http = new HttpClient(new Fake(async request =>
        {
            calls++;
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://tapi.bale.ai/" + (business ? "business/bot2:business/" : "bot1:bot/") + method,
                request.RequestUri!.AbsoluteUri);
            if (part is null)
            {
                Assert.Equal("application/json", request.Content!.Headers.ContentType!.MediaType);
                Assert.True(JsonNode.DeepEquals(body, JsonNode.Parse(await request.Content.ReadAsStringAsync())));
            }
            else
            {
                Assert.Equal("multipart/form-data", request.Content!.Headers.ContentType!.MediaType);
                var parts = Assert.IsType<MultipartFormDataContent>(request.Content).ToArray();
                Assert.Contains(parts, item => item.Headers.ContentDisposition!.Name!.Trim('"') == part &&
                    item.Headers.ContentDisposition!.FileName!.Contains(".png"));
                Assert.Contains(parts, item => item.Headers.ContentDisposition!.Name!.Trim('"') == body.First().Key);
            }
            return Response("{\"ok\":true,\"result\":" + expected + "}");
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot", "2:business");
        var operation = BaleClient.Find(method);
        try
        {
            if (part is not null)
                await System.IO.File.WriteAllBytesAsync(path, [1, 2, 3]);
            var files = part is null ? null : new Dictionary<string, string> { [part] = path };
            if (fixture["blocked"]!.GetValue<bool>())
            {
                await Assert.ThrowsAsync<ValidationException>(() => client.CallAsync(operation, body, files, business,
                    TimeSpan.FromSeconds(4), default));
                Assert.Equal(0, calls);
                return;
            }
            var value = await client.CallAsync(operation, body, files, business, TimeSpan.FromSeconds(4), default);
            Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(expected).RootElement, value));
            Assert.Equal(1, calls);
        }
        finally { System.IO.File.Delete(path); }
    }

    [Theory]
    [InlineData(400, "{\"ok\":false,\"error_code\":400}", "http")]
    [InlineData(401, "{\"ok\":false}", "http")]
    [InlineData(403, "{\"ok\":false}", "http")]
    [InlineData(429, "{\"ok\":false,\"parameters\":{\"retry_after\":1}}", "http")]
    [InlineData(500, "{\"ok\":false}", "http")]
    [InlineData(200, "{\"ok\":false,\"description\":\"1:bot 989111111111\"}", "provider")]
    [InlineData(200, "{broken", "protocol")]
    [InlineData(200, "{\"ok\":true}", "protocol")]
    public async Task MutationErrorsAreSafeAndNeverRetried(int status, string body, string kind)
    {
        var calls = 0;
        using var http = new HttpClient(new Fake(_ =>
        {
            calls++;
            return Task.FromResult(Response(body, status));
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, "1:bot");
        var error = await Assert.ThrowsAsync<BaleException>(() => client.DeleteWebhookAsync(default));
        Assert.Equal(kind, error.Kind);
        Assert.Equal(1, calls);
        Assert.DoesNotContain("1:bot", error.ToString());
        Assert.DoesNotContain("989111111111", error.ToString());
    }

    internal static HttpResponseMessage Response(string body, int status = 200) =>
        new((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    internal sealed class Fake(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request);
    }
}
