using Bale.Core;
using Bale.MiniAppHost;

var profile = Environment.GetEnvironmentVariable("BALE_PROFILE") ?? "default";
var live = Environment.GetEnvironmentVariable("BALE_HOST_LIVE") == "1";
var url = Environment.GetEnvironmentVariable("BALE_HOST_URL") ?? "http://127.0.0.1:5080";
await MiniHost.Build(BaleSettings.FromEnvironment(profile), live, url).RunAsync();
