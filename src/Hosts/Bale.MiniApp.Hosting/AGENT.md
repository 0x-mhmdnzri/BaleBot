# Bale.MiniApp.Hosting | Shared web host

Follow the [project instructions](../../../AGENTS.md).

- Keep composition in `Hosting`, session and invoice endpoints and assets under `Features/MiniApp`, and webhook intake and worker hosting under `Features/Webhooks`.
- Keep endpoints thin. Delegate signature checks and wallet behavior to the relevant service and durable state to `Bale.Data`.
- Verify Mini App signatures before session creation. Preserve replay protection, payer binding, rate limiting, browser security headers and SDK capability checks.
- Protect the webhook path secret and persist the update before returning success. Keep route or header credentials out of diagnostics.
- Verify shared behavior through local HTTP tests and run SDK fallback tests after browser changes. Both executable entry points use this library.

[Shopify host guide](../../../Shopify-3468a24c16bab4cf0611860809ea543e8a6c6ae7/src/Hosts/Bale.WebApi/AGENT.md)
