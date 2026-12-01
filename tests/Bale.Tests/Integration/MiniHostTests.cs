using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Bale.Client;
using Bale.Core;
using Bale.MiniAppHost;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bale.Tests;

public sealed class MiniHostTests : IDisposable
{
    private const string InitData = "query_id=q&user=%7B%22id%22%3A17%2C%22first_name%22%3A%22Ali%22%7D&auth_date=10000&hash=" +
        "fcbdb2d27252c8efd5686b2b8e8e3c3c919866ba03e69f7a92918bdd3b690255";
    private readonly string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData(10000, true)]
    [InlineData(10301, false)]
    [InlineData(9969, false)]
    public void ChecksIndependentSignatureAndTimestamp(long now, bool valid)
    {
        var verify = () => MiniApp.Validate(InitData, "1:fixture", new Clock(now), TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(30));
        if (valid)
            Assert.Equal(17, verify().User.Id);
        else
            Assert.Throws<ValidationException>(() => verify());
    }

    [Fact]
    public void RejectsDuplicateFieldsAndTampering()
    {
        Assert.Throws<ValidationException>(() => MiniApp.Validate(InitData + "&auth_date=10000", "1:fixture",
            new Clock(10000), TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(30)));
        Assert.Throws<ValidationException>(() => MiniApp.Validate(InitData.Replace("Ali", "Bob"), "1:fixture",
            new Clock(10000), TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public async Task HostedAssetsSessionsPaymentAuthorizationAndWebhook()
    {
        const string webhook = "0123456789abcdef0123456789abcdef";
        var clock = new Clock(10000);
        var settings = new BaleSettings("test", directory, "1:fixture", null, null,
            Convert.ToBase64String(new byte[32]), null, webhook);
        var state = settings.OpenState(clock);
        state.ReserveOrder("owned", 100, 17);
        state.Issuance("owned", "issued", "invoice-fixture");
        state.ReserveOrder("unowned", 200, 21);
        state.Issuance("unowned", "issued", "invoice-private");
        await using var host = MiniHost.Build(settings, true, "http://127.0.0.1:0", clock: clock);
        await host.StartAsync();
        var address = host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var http = new HttpClient { BaseAddress = new Uri(address) };
        var home = await http.GetAsync("/");
        Assert.Contains("https://tapi.bale.ai/miniapp.js", await home.Content.ReadAsStringAsync());
        Assert.Contains("frame-ancestors", home.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Contains("invoiceClosed", await http.GetStringAsync("/app.js"));

        var invalid = await http.PostAsJsonAsync("/api/session", new { initData = InitData.Replace("Ali", "Bob") });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var session = await http.PostAsJsonAsync("/api/session", new { initData = InitData });
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/session", new { initData = InitData })).StatusCode);
        var access = (await session.Content.ReadFromJsonAsync<JsonObject>())!["access"]!.GetValue<string>();
        http.DefaultRequestHeaders.Add("X-Bale-Session", access);
        var invoice = await http.PostAsJsonAsync("/api/invoice", new { orderId = "owned" });
        Assert.Contains("invoice-fixture", await invoice.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync("/api/invoice", new { orderId = "unowned" })).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync("/webhook/invalid", new { update_id = 17 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync("/webhook/" + webhook,
            new StringContent("{bad", Encoding.UTF8, "application/json"))).StatusCode);
        for (var index = 0; index < 2; index++)
            Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsJsonAsync("/webhook/" + webhook, new { update_id = 17 })).StatusCode);
        Assert.Equal(0, state.Receive([new() { UpdateId = 17 }], false));
        await host.StopAsync();
    }

    [Fact]
    public void FormatsAndBuildsDocumentedLinks()
    {
        Assert.Equal("https://ble.ir/bot?start=a%26b", LocalTools.Link("start", "bot", "a&b"));
        Assert.Equal("https://ble.ir/bot/shop?startapp", LocalTools.Link("miniapp", "bot", null, "shop"));
        Assert.Equal("https://ble.ir/post/42/31/22", LocalTools.Link("message", "https://ble.ir/post/42/31/22", null));
        Assert.Equal("*سلام*", LocalTools.Format("bold", "سلام"));
        Assert.Equal("[سلام](uid:42)", LocalTools.Format("uid", "سلام", "42"));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            foreach (var file in Directory.GetFiles(directory))
                System.IO.File.Delete(file);
            Directory.Delete(directory);
        }
    }

    private sealed class Clock(long stamp) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeSeconds(stamp);
    }
}
