using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Bale.Client;
using Bale.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Bale.MiniAppHost;

internal static class WebhookEndpoints
{
    internal static void Map(WebApplication app, string webhook)
    {
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(webhook));
        app.MapPost("/webhook/{key}", async (string key, HttpContext context, BaleState state) =>
        {
            if (!CryptographicOperations.FixedTimeEquals(expected, SHA256.HashData(Encoding.UTF8.GetBytes(key))))
                return Results.NotFound();
            if (!context.Request.HasJsonContentType())
                return Results.BadRequest();
            try
            {
                var update = await JsonSerializer.DeserializeAsync<Update>(context.Request.Body, BaleClient.Json, context.RequestAborted);
                if (update is null)
                    return Results.BadRequest();
                state.Receive([update], false);
                return Results.NoContent();
            }
            catch (Exception ex) when (ex is ValidationException or JsonException or BadHttpRequestException)
            { return Results.BadRequest(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return Results.StatusCode(503); }
        });
    }
}
