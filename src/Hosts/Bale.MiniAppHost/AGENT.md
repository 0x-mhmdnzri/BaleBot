# Bale.MiniAppHost | Web entry point

Follow the [project instructions](../../../AGENTS.md).

- Keep `Program.cs` focused on local configuration, opt-in mode and starting the shared `Bale.MiniApp.Hosting` application.
- Place route handlers, worker registration, security headers and browser assets in [shared hosting](../Bale.MiniApp.Hosting/AGENT.md).
- Preserve standalone startup, cancellation, and existing HTTP or HTTPS binding rules. Verify startup and `GET /healthz` locally when changing this project.

[Shopify host guide](../../../Shopify-3468a24c16bab4cf0611860809ea543e8a6c6ae7/src/Hosts/Bale.WebApi/AGENT.md)
