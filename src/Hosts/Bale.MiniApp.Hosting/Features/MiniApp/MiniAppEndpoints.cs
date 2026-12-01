using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Bale.Client;
using Bale.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Bale.MiniAppHost;

internal static class MiniAppEndpoints
{
    private static readonly TimeSpan SessionLife = TimeSpan.FromMinutes(10);

    internal static void MapAssets(WebApplication app)
    {
        app.MapGet("/", () => Asset("index.html", "text/html; charset=utf-8"));
        app.MapGet("/app.js", () => Asset("app.js", "text/javascript; charset=utf-8"));
        app.MapGet("/app.css", () => Asset("app.css", "text/css; charset=utf-8"));
    }

    internal static void MapSessions(WebApplication app, BaleSettings settings)
    {
        var sessions = new ConcurrentDictionary<string, (long User, DateTimeOffset Expires)>(StringComparer.Ordinal);
        app.MapPost("/api/session", async (HttpContext context, BaleState state, TimeProvider time) =>
        {
            if (!context.Request.HasJsonContentType())
                return Results.BadRequest();
            try
            {
                var input = await context.Request.ReadFromJsonAsync<SessionRequest>(context.RequestAborted);
                var identity = MiniApp.Validate(input?.InitData ?? "", settings.BotToken!, time, TimeSpan.FromMinutes(5),
                    TimeSpan.FromSeconds(30));
                var now = time.GetUtcNow();
                foreach (var item in sessions.Where(item => item.Value.Expires <= now))
                    sessions.TryRemove(item.Key, out _);
                if (sessions.Count >= 5000)
                    return Results.StatusCode(503);
                if (!state.UseMiniAppHash(identity.Hash, identity.AuthDate + 300))
                    return Results.StatusCode(409);
                var access = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                sessions[access] = (identity.User.Id, now.Add(SessionLife));
                return Results.Ok(new { access });
            }
            catch (Exception ex) when (ex is ValidationException or JsonException or BadHttpRequestException)
            { return Results.BadRequest(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return Results.StatusCode(503); }
        }).RequireRateLimiting("session");

        app.MapPost("/api/invoice", async (HttpContext context, BaleState state, TimeProvider time) =>
        {
            if (!context.Request.HasJsonContentType())
                return Results.BadRequest();
            var access = context.Request.Headers["X-Bale-Session"].ToString();
            if (!sessions.TryGetValue(access, out var session) || session.Expires <= time.GetUtcNow())
                return Results.Unauthorized();
            try
            {
                var input = await context.Request.ReadFromJsonAsync<InvoiceRequest>(context.RequestAborted);
                var invoice = state.InvoiceForPayer(input?.OrderId ?? "", session.User);
                return invoice is null ? Results.NotFound() : Results.Ok(new { invoice });
            }
            catch (Exception ex) when (ex is JsonException or BadHttpRequestException) { return Results.BadRequest(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return Results.StatusCode(503); }
        }).RequireRateLimiting("session");
    }

    private static IResult Asset(string name, string contentType) =>
        Results.Stream(typeof(MiniAppEndpoints).Assembly.GetManifestResourceStream("Bale.MiniAppHost.Assets." + name)!, contentType);

    private sealed record SessionRequest(string InitData);
    private sealed record InvoiceRequest(string OrderId);

}
