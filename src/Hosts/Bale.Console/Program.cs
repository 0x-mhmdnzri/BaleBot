using System.Text;
using Bale.Cli;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = new UTF8Encoding(false);
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    stop.Cancel();
};
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [] });
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddSingleton(sp => new Workbench(Console.In, Console.Out, Console.Error,
    sp.GetRequiredService<ILoggerFactory>()));
using var host = builder.Build();
var workbench = host.Services.GetRequiredService<Workbench>();
return await workbench.RunAsync(args, !Console.IsInputRedirected, stop.Token);
