using System.Threading.RateLimiting;
using Bale.Client;
using Bale.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Bale.MiniAppHost;

public static class MiniHost
{
    public static WebApplication Build(BaleSettings settings, bool live, string url,
        HttpMessageHandler? testHandler = null, TimeProvider? clock = null)
    {
        Validation.Check(Uri.TryCreate(url, UriKind.Absolute, out var address) &&
            (address.Scheme == "https" || address.Scheme == "http" && address.IsLoopback) &&
            address.UserInfo.Length == 0 && address.AbsolutePath == "/", "Use HTTPS or loopback HTTP for the host.");
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });
        builder.WebHost.UseUrls(url);
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 262_144);
        builder.Logging.ClearProviders();
        builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Logging.AddFilter("Microsoft", LogLevel.None);
        builder.Services.AddSingleton(clock ?? TimeProvider.System);
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("session", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new()
                {
                    PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                }));
        });
        var webhook = live ? settings.WebhookSecret : null;
        if (webhook is not null)
            Validation.Check(webhook.Length is >= 32 and <= 128 && webhook.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'),
                "Webhook path secret must contain 32–128 URL-safe characters.");

        if (live)
        {
            builder.Services.AddSingleton(settings.OpenState(clock));
            builder.Services.AddSingleton(_ => testHandler is null ? BaleClient.NewHttpClient() : new HttpClient(testHandler));
            builder.Services.AddSingleton(sp => new BaleClient(sp.GetRequiredService<HttpClient>(),
                sp.GetRequiredService<ILogger<BaleClient>>(), settings.BotToken));
            if (webhook is not null)
            {
                builder.Services.AddSingleton<UpdateProcessor>();
                builder.Services.AddHostedService<InboxWorker>();
            }
        }
        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.Response.Headers.ContentSecurityPolicy =
                "default-src 'none'; script-src 'self' https://tapi.bale.ai; style-src 'self'; connect-src 'self'; " +
                "frame-src https://*.bale.ai; frame-ancestors https://bale.ai https://*.bale.ai; base-uri 'none'; form-action 'none'";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            await next();
        });
        app.UseRateLimiter();
        MiniAppEndpoints.MapAssets(app);
        app.MapGet("/healthz", () => Results.Ok(new { alive = true }));
        if (!live)
            return app;

        MiniAppEndpoints.MapSessions(app, settings);
        if (webhook is not null)
            WebhookEndpoints.Map(app, webhook);
        return app;
    }
}
