using Bale.Client;
using Bale.Core;
using Bale.MiniAppHost;
using Microsoft.Extensions.Hosting;

namespace Bale.Cli;

public sealed partial class Workbench
{
    private async Task<int> RunMiniAppCommandAsync(string command, Arguments options, Globals globals,
        BaleSettings settings, CancellationToken cancellationToken)
    {
        switch (command)
        {
            case "miniapp validate":
                var initPath = options.Need("input-file");
                options.Complete();
                var identity = MiniApp.Validate(await ReadInputAsync(initPath, 16_384, cancellationToken), settings.BotToken ??
                    throw new ConfigurationException("Configure the bot token for this profile."), TimeProvider.System,
                    TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(30));
                Print(new { valid = true, identity.AuthDate });
                return 0;
            case "miniapp serve":
                var url = options.Take("url") ?? Environment.GetEnvironmentVariable("BALE_HOST_URL") ?? "http://127.0.0.1:5080";
                options.Complete();
                if (globals.DryRun) { Print(new { mode = "dry-run", service = "miniapp" }); return 0; }
                await using (var app = MiniHost.Build(settings, globals.Live, url))
                {
                    await app.StartAsync(cancellationToken);
                    error.WriteLine("Mini App host started.");
                    await app.WaitForShutdownAsync(cancellationToken);
                }
                return cancellationToken.IsCancellationRequested ? 130 : 0;
            default:
                throw new ValidationException("Unknown command. Run help for the command list.");
        }
    }
}
