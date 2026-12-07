# BaleBot

A .NET 10 library for Bale Bot, Business, and Safir, with a console workbench and an ASP.NET Core Mini App and webhook host.

## NuGet

See the [consumer README](BaleBot/README.md) for installation and a client example. Build the package from the repository root.

```powershell
dotnet pack BaleBot/BaleBot.csproj -c Release -o artifacts
```

The build produces `BaleBot.0.1.0.nupkg` and `BaleBot.0.1.0.snupkg`. Pass `-p:Version=<version>` to select a release version. Install from the local output with `dotnet add package BaleBot --version 0.1.0 --source <path-to-artifacts>`. For registry publication, use the [NuGet publishing guide](https://learn.microsoft.com/en-us/nuget/nuget-org/publish-a-package).

## Run locally

```powershell
dotnet restore BaleBot.sln
dotnet build BaleBot.sln --no-restore
dotnet test BaleBot.sln --no-build
dotnet run --project Bale.Console -- demo
dotnet run --project Bale.Console -- doctor
dotnet run --project Bale.Console -- menu
dotnet run --project Bale.Console -- coverage
```

The demo needs no credentials. It runs identity and update fixtures through the real request and response pipeline. The interactive menu uses the same commands as scripts. Use `help` for the inventory, `coverage` for the API coverage matrix, and append `--help` to an operation for its fields.

### Live inbox and replies

Run `dotnet run --project Bale.Console` in a terminal and select **Live inbox and replies (Bale)**. The equivalent command is `updates inbox --live`. The console keeps polling until you enter `back` or press Ctrl+C. Use this mode with the webhook inactive and one poller per bot.

Each incoming message emits a JSON line with the event name, update and message IDs, timestamp, chat, sender fields supplied by Bale, and text or caption when present. Credentials and phone numbers are redacted. Treat console output as private. Enter `list` to see the last 100 reply targets for the session, or enter `reply ID TEXT` with the displayed `update_id` to send a text reply to that message in its original chat and thread. The existing update processor continues handling supported payment events.

For the default inbox profile, the process environment takes precedence over `BALE_BOT_TOKEN` and `BALE_STATE_KEY` in an ignored local `.env.local` file. Named profiles use the corresponding scoped environment variables. Keep the same state key when restarting or switching update modes.

### Direct messages and broadcasts

Select **Direct message and broadcast (Bale)** from the console menu. The list shows saved private contacts for the selected bot and profile. Pick **One contact**, **Selected contacts**, or **All contacts**. For a selection, enter the displayed chat IDs separated by commas. Enter a message, review the target count, and type `SEND` to confirm.

The directory is saved in SQLite as new updates arrive via the live inbox, long polling, or webhook. It shows a masked phone hint only when the sender shared their own contact. Older messages whose update bodies have already been cleared cannot be reconstructed. Sends use each private chat's ID. Batch sends run sequentially, report each outcome, and stop on rate limiting or an unknown outcome.

```powershell
dotnet run --project Bale.Console -- messages recipients
dotnet run --project Bale.Console -- messages send --to '21,76' --text 'سلام' --dry-run
```

```powershell
dotnet run --project Bale.Console -- bot message send --chat 17 --text 'سلام' --dry-run --json
dotnet run --project Bale.Console -- bot message send --request-file samples/bot-keyboard.json --dry-run
dotnet run --project Bale.Console -- bot media album --request-file samples/bot-album.json --file photo_part=samples/demo-photo.png --dry-run
dotnet run --project Bale.Console -- business message send --request-file samples/business-message.json --dry-run
dotnet run --project Bale.Console -- safir otp --request-file samples/safir-otp.json --dry-run
dotnet run --project Bale.Console -- links build --type miniapp --target example_bot --name shop --value 'demo&test'
dotnet run --project Bale.Console -- format preview --style bold --text 'سلام'
```

The sample photo exists to exercise multipart preparation. Scalar fields accept kebab-case option names such as `--message-thread-id`. Complex values can be supplied as JSON options or with `--request-file`. Use a JSON string when you need to preserve a numeric chat ID as a string. A local upload uses `--file FIELD=PATH`. Nested multipart items refer to it with `attach://FIELD`. The client streams uploads and downloads within size limits.

`--live` enables provider calls. Use `--confirm` for payment actions, Safir sends, and destructive operations. `--dry-run` validates requests with local fixtures or files and takes precedence over `--live`. Dry-run does not contact the provider or reserve state. Success results use stdout and structured logs use stderr. Use `--json` for machine-readable help, coverage, links, and formatting. `--timeout` sets the API command budget in seconds, up to 600. Polling, reconciliation, and downloads use their own budgets.

| Exit code | Meaning |
|---|---|
| 0 | Completed, validated, or displayed offline preview |
| 2 | Invalid input, missing confirmation, or blocked request schema |
| 3 | Missing or invalid configuration or SQLite runtime |
| 4 | HTTP or provider rejection, or reconciliation mismatch |
| 5 | Protocol, transfer, timeout, or local storage failure. Check mutation outcome before repeating. |
| 6 | Safir batch has failed or unattempted recipients |
| 130 | Cancelled |

## Configure a profile

Inject secrets from a secret manager or set them in the current process environment. The default profile recognizes the variables in [.env.example](.env.example). A profile named `wallet-prod` reads `BALE_WALLET_PROD_BOT_TOKEN`, `BALE_WALLET_PROD_STATE_KEY`, and its other scoped variables. Name scopes isolate state. Keep distinct Bale bots for test and real wallet profiles.

Generate and store a stable, random 32-byte Base64 state key. The key protects queued updates and invoice references. Keep the key and SQLite backup together in your protected backup process. Restrict local state directory permissions to the service account. Store neither live keys nor production request files with source code.

```powershell
dotnet run --project Bale.Console -- bot me --live
dotnet run --project Bale.Console -- business me --live
dotnet run --project Bale.Console -- bot file download --file-id <file-id> --name photo.jpg --live
dotnet run --project Bale.Console -- bot payment inquire --transaction-id <id> --live
```

Business requires separately enabled access and credentials from Bale. Use a private destination and an existing Bale `file_id` for Business media. Safir organization keys, sender bot IDs, approved templates and credit come from the business panel. Confirm recipients before sending. Safir batches take explicit request objects containing stable unique IDs and one record per destination. They send serially, record confirmed successes, and report a zero-based result index. Restore the original IDs and payloads when continuing a batch after a failure.

## Payments and updates

Use the wallet test profile by default. Start exactly one update mode per bot before creating an invoice. Active webhooks must be removed explicitly before polling. Changing modes requires coordination because Bale retains the latest 2,000 updates for up to 24 hours.

```powershell
dotnet run --project Bale.Console -- updates webhook-info --live
dotnet run --project Bale.Console -- updates listen --live
dotnet run --project Bale.Console -- bot payment invoice --chat 17 --payer 17 --order-id demo-order --request-file samples/payment.json --dry-run
dotnet run --project Bale.Console -- bot payment link --payer 17 --order-id demo-link --request-file samples/payment.json --dry-run
```

Replace the example IDs with a controlled payer before adding `--live --confirm`. Enable real payments with a named profile, configured wallet provider token, and `--wallet live --live --confirm`. The workflow allocates an opaque invoice payload, enforces the recorded payer and IRR amount, and answers checkout asynchronously. A verified settlement or matching paid inquiry queues fulfillment. The local outbox consumer grants one SQLite entitlement per order. Use `bot payment status --order-id ID` to inspect state and `bot payment reconcile --order-id ID --live --confirm` to query a recorded checkout and update local state. If issuance is ambiguous and no checkout ID exists, keep the order and inspect activity in Bale before issuing a new invoice.

## Mini App and webhook host

```powershell
dotnet run --project Bale.Console -- miniapp serve
dotnet run --project Bale.Console -- miniapp serve --profile wallet-test --live
```

The loopback default is `http://127.0.0.1:5080`. Use public HTTPS on port 443 or 88, terminate TLS in Kestrel or forward from a trusted reverse proxy. Keep loopback HTTP private. Generate an unguessable webhook path secret and pass it through `BALE_WEBHOOK_SECRET` or its profile-scoped equivalent. Set `BALE_WEBHOOK_URL` to the corresponding public HTTPS URL ending in `/webhook/<secret>`, then run `updates webhook-set --live` with the same profile. Configure access logging to omit the webhook path. Receipt returns 204 after SQLite persistence, and provider retries are deduplicated.

In BotFather, register the public HTTPS address as the main Mini App, a named direct app, or a menu button. Launch from a documented inline or reply `web_app` button when needed. The companion reads the official SDK, validates initData on the server, and uses an in-memory short-lived session. The browser can open the invoice associated with its verified payer identity. Use the bot-side payment status as the settlement record. To validate a captured initData value locally, place it in a protected file and run `miniapp validate --input-file PATH`. [BotFather and Mini App instructions](https://docs.bale.ai/miniapp)

## Operations

The library, test project and executable samples live at the repository root. `Directory.Build.props` holds the shared .NET settings and `Directory.Packages.props` pins the test dependencies.

| Project | Responsibility |
|---|---|
| [BaleBot](BaleBot) | Packable library for API clients, contracts, workflows, SQLite state and Mini App hosting |
| [Bale.Console](Bale.Console) | Interactive and scriptable CLI |
| [Bale.MiniAppHost](Bale.MiniAppHost) | Standalone ASP.NET Core entry point |
| [Bale.Tests](Bale.Tests) | Contract, integration and browser tests with their fixtures |

Both entry points use the shared Mini App hosting in the BaleBot library. Run the standalone host with `dotnet run --project Bale.MiniAppHost`. SQLite uses `winsqlite3.dll` on Windows and the system SQLite library on Linux or macOS.

The `Bale.Client`, `Bale.Core`, and `Bale.Core.Payments` .NET meters expose attempt outcomes, latency, throttling, inbox receipt, duplicates, backlog, and reconciliation mismatches. Use the meter names with your runtime metrics collector. Optional SDK fallback tests run with `node --test Bale.Tests/miniapp-browser.test.cjs`.

- If restore cannot read the user NuGet configuration in a managed sandbox, set `APPDATA` to a workspace-local folder for that restore process and run `dotnet restore BaleBot.sln --configfile NuGet.Config`. Existing local caches can satisfy the pinned test dependencies.
- If polling reports an active webhook, inspect it with `updates webhook-info` and disable it only when switching to polling. A second poller using the same state and bot will hit the local lock.
- Check Safir credit and recipient limits after provider codes 20 or 21. Keep the same request ID for controlled retries. Provider deduplication retention is unspecified.
- If the Mini App opens blank in Bale Web, check public HTTPS, iframe policy, and any proxy-added `X-Frame-Options`. For Android, enable WebView debugging in Bale settings. Older clients may need an update. The demo keeps navigation out of browser history. [Mini App troubleshooting](https://docs.bale.ai/miniapp)
