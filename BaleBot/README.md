# BaleBot

.NET 10 library for the Bale Bot, Business, and Safir APIs. It includes typed Bot requests, an HTTP client, SQLite-backed update and payment workflows, and ASP.NET Core hosting for Mini Apps and webhooks.

## Install

Use the .NET 10 SDK. Applications that consume BaleBot use the ASP.NET Core 10 shared framework. Features that persist state require Windows SQLite (`winsqlite3.dll`) or the system SQLite library on Linux or macOS.

```sh
dotnet add package BaleBot --version 0.1.0
```

For a locally built package, add `--source <path-to-artifacts>`.

## Read a bot's identity

Set `BALE_BOT_TOKEN` in the process environment. Keep the token in a secret store for deployed applications.

```csharp
using Bale.Client;
using Microsoft.Extensions.Logging.Abstractions;

var token = Environment.GetEnvironmentVariable("BALE_BOT_TOKEN")
    ?? throw new InvalidOperationException("Set BALE_BOT_TOKEN.");
using var http = BaleClient.NewHttpClient();
var client = new BaleClient(http, NullLogger<BaleClient>.Instance, token);
var bot = await client.GetMeAsync(CancellationToken.None);
```

See the [repository README](https://github.com/0x-mhmdnzri/BaleBot#readme) for the console, Mini App host, and operational examples.
