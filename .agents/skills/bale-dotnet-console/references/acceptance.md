# Acceptance and delivery gates

## Test requirements
- One contract test per API method: path, method, content type, field names/types, required and optional fields, successful response shape. Use fake HttpMessageHandler, no real token or network. Verify method inventory parity automatically; coverage cannot be green merely because a DTO exists.
- Error matrix: HTTP 400/401/403/429/500, HTTP 200 ok=false, malformed JSON, unknown fields, missing result, timeout, cancellation, retry_after, ambiguous write. Safir error_data and upload error independently. Assert token/PII redaction even on exception paths.
- Serialization: numeric/string chat IDs, large IDs, nullable bool false vs absent, zero vs absent, Persian UTF-8, nested keyboard, exact unusual wire casing, media polymorphism, unknown update fallback.
- Media: local file, file_id, allowed URL, multipart part names, mixed album rules, invalid paths/size/extension, cleanup on cancellation, download filename traversal. Verify business rejects unsupported media upload.
- Polling: checkpoint restart, duplicate batch, crash before/after persistence, ordering, unknown updates, cancellation; webhook: durable receipt before 2xx, duplicate receipt, invalid route/body and storage failure.
- Payments: test token default, live confirmation guard, amount/currency mismatch, duplicate/out-of-order success, pre-checkout deadline, no fulfillment at approval, reconciliation pending/failed/rejected/paid, durable exactly-once effect via transactional outbox and idempotent downstream consumer.
- Safir: normalization, numeric OTP including leading zeros, secure/template payload, same request_id across retries, changed body rejection, partial batch failure, credit/rate-limit handling, safe file upload.
- Mini App: valid/invalid HMAC fixture, duplicate keys, tampered user, stale/future auth_date, replay, contact mismatch, unsupported SDK version, link encoding and browser fallback. Browser real-client tests explicitly separate.
- CLI: every operation reachable, help text, missing options, invalid input, dry-run no network, mutation confirmation, JSON output, exit codes, cancellation, no secret echo.

## Required runnable examples
```
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Bale.Console -- demo
dotnet run --project src/Bale.Console -- coverage
dotnet run --project src/Bale.Console -- doctor
dotnet run --project src/Bale.Console -- bot me --live
dotnet run --project src/Bale.Console -- bot message send --chat <test-chat> --text "سلام" --dry-run
dotnet run --project src/Bale.Console -- updates listen --live
dotnet run --project src/Bale.Console -- bot payment inquire --transaction-id <id> --live
dotnet run --project src/Bale.Console -- safir otp --request-file samples/safir-otp.json --dry-run
```
Use actual implemented syntax in README and scripts; these are expected examples, adjust consistently if parser requires different syntax. Never run examples with real mutations without operator consent.

## Deliverables
Source solution, pinned dependencies, README, sanitized appsettings.example.json or env example, samples per feature group, fake fixtures, tests, coverage report, architecture overview, manual BotFather/business onboarding, operational troubleshooting, security notes. Provide explicit status for each item: Implemented+ContractTested, LiveVerified, ManualClientOnly, BlockedByDocs, BlockedByCredentials. No fabricated live verification. Document all discrepancies with source URL and exact section, not copied full documentation. Include build/test output and actual SDK version. Stop only after all unblocked tasks are done. If live credentials absent, deliver fully functioning offline workbench and actionable live test instructions; never request tokens in chat.
