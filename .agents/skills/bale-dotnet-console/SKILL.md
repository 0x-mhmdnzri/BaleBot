---
name: bale-dotnet-console
description: Build, extend, test and audit a comprehensive C# console application for Bale Bot API, Business API, Safir messaging, payments, deep links, message formatting and Mini App integration. Use whenever implementing or debugging Bale integrations; verify all wire contracts against official Bale documentation before coding.
---

# Mission
Build a runnable, maintainable .NET console API workbench covering every documented Bale operation, not merely a chatbot demo. Use English identifiers and documentation; Persian CLI samples must render correctly. Default to .NET 10 LTS when available, otherwise use the installed supported LTS and document the choice. Never claim an endpoint works without evidence.

## Mandatory execution order
1. Inspect repository, existing conventions, installed SDK (`dotnet --info`), and user requirements. Preserve existing work. If empty, initialize solution and projects.
2. Read `references/feature-matrix.md`, `references/contracts-and-security.md`, `references/acceptance.md`. Fetch official pages listed there, follow relevant headings, and record retrieval date. The supplied inventory is a starting point, not an immutable API schema.
3. Create `docs/api-coverage.md` with one row per documented operation, model, UI-only capability and event: source URL/anchor, required/optional wire fields, type, result, limits, implementation file, CLI command, test, status. Mark discrepancies explicitly. No guessed wire fields. If browsing unavailable, implement only verified contracts and mark remaining items blocked.
4. Implement transport, DTOs, validation, CLI, then each feature group. Add tests alongside each feature. Run build and tests after each group; fix failures before moving on.
5. Produce README, configuration template, runnable sample scripts, offline demo, capability report and explicit live-test limitations. Do not stop at scaffolding, pseudo-code or TODOs for verified capabilities.

## Architecture
Prefer a small modular solution, not microservices or unnecessary CQRS:
```
BaleConsole.sln
src/Bale.Console/          # Program, command routing, interactive menus, hosted workers
src/Bale.Client/           # Bot, Business, Safir, transport, contracts, validation
src/Bale.Core/             # event dispatch, payment workflow, state, link/format helpers
src/Bale.MiniAppHost/      # optional ASP.NET Core companion for real browser SDK and webhook
 tests/Bale.Tests/         # unit, contract, integration with fake HTTP
 docs/                     # coverage, configuration, troubleshooting
```
Use Generic Host, DI, typed HttpClient, System.Text.Json, IOptions validation, TimeProvider, CancellationToken, async Task, structured logging. Use built-in CLI parsing or a maintained package with pinned version. No Telegram SDK assumption. Keep API clients independent of console UI. Use SQLite for durable inbox, outbox, payment state and polling checkpoint; in-memory mode only for offline demo. No PostgreSQL/Redis requirement for this workbench. Avoid unnecessary abstractions; separate Bot, Business and Safir credentials and wire types.

## CLI contract
Support both interactive menu and scriptable subcommands. Global flags: `--dry-run`, `--json`, `--profile`, `--timeout`, `--help`; explicit `--live` for network mutations, `--confirm` for payments, bulk and destructive operations. Dry-run is local, no network side effects. Default offline demo uses fixtures. Read secrets from env/user-secrets, not CLI arguments. Noninteractive commands fail if required values absent. JSON output to stdout, redacted logs to stderr. Exit codes: 0 success, 2 validation, 3 configuration, 4 remote failure, 5 transport/unknown outcome, 6 partial batch failure, 130 cancellation. Document these as local conventions, not provider codes.

Menus: Identity; Updates; Messaging; Media; Keyboards; Chat admin; Topics; Commands; Stickers; Payments; Business messaging; Safir; Mini App; Formatting; Deep links; Diagnostics. Every API operation gets a typed CLI command and an interactive path. Provide `coverage`, `doctor`, `demo`, `bot raw` (explicit opt-in, allowlisted host, redacted output), `updates listen`, `updates webhook-info`, `miniapp validate`, `miniapp serve`, `links build`, `format preview`. Use `--request-file` for complex JSON, with validation and schema examples. Show selected profile and target before mutation. Never hardcode real recipient IDs.

## Implementation invariants
- Treat official documentation as authoritative, not Telegram compatibility or this skill's illustrative DTOs. Exact API method names and wire casing matter (including unusual names). Use explicit JsonPropertyName when needed.
- Model optional values as nullable; omit nulls, preserve explicit false/zero. Use long for numeric IDs and money in IRR; string for opaque IDs. Represent chat ID string-or-integer without lossy conversion. Preserve unknown response fields/enums and unknown update variants; validate outgoing enums strictly.
- Separate transport failure, HTTP failure, provider envelope failure, validation, cancellation and unknown outcome. Never print raw tokens or phone numbers. No automatic retry of ambiguous non-idempotent writes.
- Support local files, URLs and file IDs only where documented; use streamed multipart, unique attach names, disposal, limits and file-source discriminators. No automatic fetch of arbitrary URLs by local client. Download only to explicit safe paths.
- Payment approval is not payment success. Default test provider token; live transfers require explicit profile and confirmation. Durable idempotent fulfillment and reconciliation required.
- Mini App JavaScript cannot run natively in CLI. Implement real browser demo in companion host, CLI tools for link creation, validation and configuration, and document BotFather manual tasks. Never simulate native capabilities as genuine.
- Use official docs for any numeric constraint not verified in references. Distinguish documented limitations, local safety limits, and unknowns.

## Definition of done
All feature rows are implemented and tested or explicitly blocked with reason; no silently omitted method. `dotnet build` and `dotnet test` succeed, offline demo runs without credentials, live smoke tests are opt-in and use controlled recipients. Report exact commands run, results, unresolved documentation gaps and any features requiring organization approval or real client interaction. See acceptance reference for detailed gates.
