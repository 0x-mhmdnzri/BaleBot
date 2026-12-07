using System.Text.Json.Nodes;
using Bale.Cli;
using Bale.Client;
using Bale.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Bale.Tests;

[Collection("Process environment")]
public sealed class SafirTests
{
    [Theory]
    [InlineData("۰۹۱۲۳۴۵۶۷۸۹")]
    [InlineData("+989123456789")]
    [InlineData("989123456789")]
    public void NormalizesPhone(string input) => Assert.Equal("989123456789", SafirRequest.NormalizePhone(input));

    [Fact]
    public async Task ReservesBeforeSendingAndRetriesWithIdenticalBody()
    {
        var db = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".sqlite");
        var ledger = new SafirLedger(db);
        var attempts = new List<string>();
        using var http = new HttpClient(new ApiContractTests.Fake(async request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://safir.bale.ai/api/v3/send_message", request.RequestUri!.AbsoluteUri);
            Assert.Equal("test-key", request.Headers.GetValues("api-access-key").Single());
            Assert.Equal("application/json", request.Content!.Headers.ContentType!.MediaType);
            attempts.Add(await request.Content.ReadAsStringAsync());
            return attempts.Count == 1
                ? ApiContractTests.Response("""{"error_data":[{"phone_number":"989123456789","code":3}]}""")
                : ApiContractTests.Response("""{"message_id":"message","error_data":null}""");
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, null, safirKey: "test-key");
        var body = JsonNode.Parse("""
            {"request_id":"case-1","bot_id":17,"phone_number":"09123456789","message_data":{"otp_message":{"otp":"0012"}}}
            """)!.AsObject();
        try
        {
            var result = await client.SendSafirAsync(body, ledger, TimeSpan.FromSeconds(4), default);
            Assert.Equal("message", result.MessageId);
            Assert.Equal(2, attempts.Count);
            Assert.Equal(attempts[0], attempts[1]);
            Assert.Contains("\"otp\":\"0012\"", attempts[0]);
            Assert.Contains("989123456789", attempts[0]);
            Assert.Equal("message", (await client.SendSafirAsync(body, new SafirLedger(db), TimeSpan.FromSeconds(4), default)).MessageId);
            body["message_data"]!["otp_message"]!["otp"] = "9000";
            await Assert.ThrowsAsync<ValidationException>(() =>
                client.SendSafirAsync(body, new SafirLedger(db), TimeSpan.FromSeconds(4), default));
            Assert.Equal(2, attempts.Count);
        }
        finally { System.IO.File.Delete(db); }
    }

    [Theory]
    [InlineData("""{"file_id":"fixture"}""", null)]
    [InlineData("""{"error":{"code":20}}""", 20)]
    [InlineData("""{"error_data":[{"code":4}]}""", 4)]
    public async Task UploadUsesOneMultipartFileAndReadsBothErrorShapes(string response, int? code)
    {
        var path = Path.GetTempFileName();
        using var http = new HttpClient(new ApiContractTests.Fake(request =>
        {
            Assert.Equal("https://safir.bale.ai/api/v3/upload_file", request.RequestUri!.AbsoluteUri);
            var part = Assert.Single(Assert.IsType<MultipartFormDataContent>(request.Content));
            Assert.Equal("file", part.Headers.ContentDisposition!.Name!.Trim('"'));
            return Task.FromResult(ApiContractTests.Response(response));
        }));
        var client = new BaleClient(http, NullLogger<BaleClient>.Instance, null, safirKey: "test-key");
        try
        {
            var upload = () => client.UploadSafirAsync(path, TimeSpan.FromSeconds(4), default);
            if (code is null)
                Assert.Equal("fixture", (await upload()).FileId);
            else
                Assert.Equal(code, (await Assert.ThrowsAsync<BaleException>(upload)).ProviderCode);
        }
        finally { System.IO.File.Delete(path); }
    }

    [Fact]
    public async Task BatchReportsPartialFailureAndSkipsKnownSuccessOnRestart()
    {
        const string keyVariable = "BALE_SAFIR_CLI_SAFIR_ACCESS_KEY";
        const string stateVariable = "BALE_STATE_DIR";
        var savedKey = Environment.GetEnvironmentVariable(keyVariable);
        var savedRoot = Environment.GetEnvironmentVariable(stateVariable);
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var requestPath = Path.Combine(root, "batch.json");
        await System.IO.File.WriteAllTextAsync(requestPath, """
            [
              {"request_id":"one","bot_id":17,"phone_number":"09000000001","message_data":{"message":{"text":"demo"}}},
              {"request_id":"two","bot_id":17,"phone_number":"09000000002","message_data":{"message":{"text":"demo"}}},
              {"request_id":"three","bot_id":17,"phone_number":"09000000003","message_data":{"message":{"text":"demo"}}}
            ]
            """);
        Environment.SetEnvironmentVariable(keyVariable, "fake-organization-key");
        Environment.SetEnvironmentVariable(stateVariable, root);
        var requests = new List<string>();
        var stdout = new StringWriter();
        using var cli = new Workbench(TextReader.Null, stdout, TextWriter.Null, NullLoggerFactory.Instance,
            new ApiContractTests.Fake(async request =>
            {
                var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!;
                var id = body["request_id"]!.GetValue<string>();
                requests.Add(id);
                return id == "one" ? ApiContractTests.Response("""{"message_id":"first","error_data":null}""") :
                    ApiContractTests.Response("""{"error_data":[{"code":20,"phone_number":"989000000002"}]}""");
            }));
        try
        {
            string[] args = ["safir", "batch", "--profile", "safir-cli", "--request-file", requestPath, "--live", "--confirm"];
            Assert.Equal(6, await cli.RunAsync(args, false, default));
            Assert.Equal(6, await cli.RunAsync(args, false, default));
            Assert.Equal(new[] { "one", "two", "two" }, requests);
            Assert.Contains("not_attempted", stdout.ToString());
            Assert.DoesNotContain("989000000002", stdout.ToString());
            Assert.DoesNotContain("fake-organization-key", stdout.ToString());
        }
        finally
        {
            Environment.SetEnvironmentVariable(keyVariable, savedKey);
            Environment.SetEnvironmentVariable(stateVariable, savedRoot);
            var profileDir = Path.Combine(root, "safir-cli");
            if (Directory.Exists(profileDir))
            {
                foreach (var file in Directory.GetFiles(profileDir)) System.IO.File.Delete(file);
                Directory.Delete(profileDir);
            }
            System.IO.File.Delete(requestPath);
            Directory.Delete(root);
        }
    }
}
