using Bale.Core;
using Microsoft.Extensions.Hosting;

namespace Bale.MiniAppHost;

internal sealed class InboxWorker(UpdateProcessor processor) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => processor.ProcessAsync(stoppingToken);
}
