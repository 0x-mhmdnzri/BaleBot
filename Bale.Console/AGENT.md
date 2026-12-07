# Bale.Console — Console entry point

Follow the [project instructions](../AGENTS.md). Keep startup and cancellation in `Program.cs`, commands in `Features/Workbench`, and reusable API and workflow code in `BaleBot`. Keep credentials out of arguments, output, and diagnostics. Verify CLI changes with the offline demo and relevant integration tests.

## Legacy Web API template

The following rules document the original Web API template and apply to that template.

The only executable project. It owns controllers, the HTTP pipeline, Swagger and the composition of all libraries. The
global rules in the root [AGENTS.md](../AGENTS.md) always apply.

## Placement and dependencies

- Every feature must have a named folder under `Features/<Capability>/`, even when it has only one file. Reuse the
  existing folder when extending a capability. Use PascalCase folder names that describe the capability.
- Keep each feature's controllers, endpoint filters and HTTP helpers together in its capability folder. Keep request
  and response records in `Bale.Dto` and business logic in `Bale.Service`.
- Place shared HTTP code in `Http/`, grouped by responsibility (`ModelBinding/`, `Security/`, `Serialization/`). Keep
  host-wide registration and the middleware pipeline in `Hosting/`.
- Reserve the project root for `Program.cs`, the project file, configuration and project documentation. When adding or
  moving files, check that each feature file lives under its capability folder and each shared file has a clear owner.
- Launch profiles live in this project's `Properties/launchSettings.json`. Configuration lives in `appsettings*.json`
  (database settings under `ConnectionStrings:BaleDb`).
- This project references the libraries. No library may reference this project.

## Controllers

- Use controllers with `[ApiController]` and `ControllerBase`. **Do not use Minimal APIs.**
- Keep controllers thin. No business logic and no conditional business rules. A controller only:
    1. receives the validated request DTO / route / query values,
    2. calls services step by step,
    3. maps the result to an HTTP response.
- When a task needs several business services, inject them all into the controller and call them in order. Services
  never call each other. If the steps need atomicity or a transaction, **stop and ask**.
- Take `CancellationToken` in every action and pass it to every service call.
- Define the route on the controller/action (`[Route]`, `[HttpGet("...")]`) and document every response code with
  `[ProducesResponseType]`.
- Accept request records from `Bale.Dto` and return response records. Never expose entities. Validate query params
  (`page`, `pageSize`, ...) with attributes (see the Dto layer).

```csharp
[ApiController]
[Route("health")]
public sealed class HealthController(IDatabaseReadinessService readiness) : ControllerBase
{
    [HttpGet("ready")]
    [EndpointName("Health.Ready")]
    [ProducesResponseType<ReadinessResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ReadinessResponse>> ReadyAsync(CancellationToken cancellationToken)
    {
        if (await readiness.CanConnectAsync(cancellationToken))
            return Ok(new ReadinessResponse("ready", "connected"));

        return StatusCode(StatusCodes.Status503ServiceUnavailable, value: null);
    }
}
```

## HTTP contract and routing

These rules apply to all new or modified public actions. Preserve existing client contracts; do not silently migrate legacy routes or payloads.

- Use explicit attribute routing. Business routes follow `api/v{version:apiVersion}/resources` once versioning is configured. Use lowercase plural resource nouns and kebab-case URL segments (`service-groups`). Do not use `[controller]` or `[action]` tokens.
- Use camelCase route placeholders (`{companyId:long}`), with constraints matching the actual identifier type. Prefer canonical URLs without trailing slashes or file extensions.
- Use nested routes only for meaningful resource relationships; normally limit nesting to two resource levels. Verify parent-child ownership, not just existence.
- Use GET for reads (safe), POST for creation or explicit commands, PUT for full replacement, PATCH for partial changes, DELETE for removal. PUT and DELETE must preserve idempotent semantics. Never mutate state using GET.
- Prefer resource nouns over verbs for CRUD. Explicit commands may use a kebab-case action suffix (e.g. `POST /api/v1/members/12/reset-password`).
- Do not put credentials, tokens or sensitive personal data in URLs. HTTPS does not prevent URL logging.

| Operation | Method and path | EndpointName |
| --- | --- | --- |
| List | `GET /api/v1/companies` | `V1.Companies.GetAll` |
| Read | `GET /api/v1/companies/{companyId}` | `V1.Companies.GetById` |
| Create | `POST /api/v1/companies` | `V1.Companies.Create` |
| Replace | `PUT /api/v1/companies/{companyId}` | `V1.Companies.Update` |
| Partial update | `PATCH /api/v1/companies/{companyId}/status` | `V1.Companies.ChangeStatus` |
| Remove | `DELETE /api/v1/companies/{companyId}` | `V1.Companies.Delete` |
| Related list | `GET /api/v1/companies/{companyId}/members` | `V1.CompanyMembers.GetAll` |
| Command | `POST /api/v1/members/{memberId}/reset-password` | `V1.Members.ResetPassword` |
| Readiness | `GET /health/ready` | `Health.Ready` |

The business routes in this table are examples, not claims that those endpoints exist in Bale.

## Model binding and request contracts

| Source | Rule | Examples |
| --- | --- | --- |
| `[FromRoute]` | Resource identity or parent identity | `companyId`, `memberId` |
| `[FromQuery]` | Selection or optional request controls | `page`, `pageSize`, `search`, `status`, `sortBy`, `fromDate`, `toDate` |
| `[FromBody]` | Data required to create, replace, patch or execute a command | creation DTO, status change DTO |
| `[FromHeader]` | Protocol metadata and conditional controls | `Idempotency-Key`, `If-Match` |
| `[FromForm]` | Form or multipart content | file upload |

- Explicitly annotate externally bound parameters. `CancellationToken` is framework-bound; do not annotate it as input.
- Use records from `Bale.Dto` for request and response contracts. Group related query parameters into a query record. Use at most one body-bound parameter per action.
- Keep resource IDs in the route; do not duplicate them in the body. Never trust client-supplied actor IDs, roles or tenant claims as authenticated identity.
- Use query parameters for filters, pagination, sorting and projections; never use them as the primary payload for mutations. Query controls may be used with non-GET methods when justified.
- Avoid GET and DELETE request bodies. For exceptionally complex or sensitive searches, consider a documented POST search endpoint after approval.
- Validate required fields, lengths, ranges, enums and formats in DTOs. Bound page size (e.g. 1–100), allowlist sort fields, validate date ranges and use deterministic pagination ordering. Business rules remain in services.
- Preserve established JSON and query naming conventions. For new contracts without an existing convention, use camelCase consistently. Do not silently rename serialized properties.
- Use ISO 8601 for date/time inputs and require an offset for timestamps where time-zone ambiguity matters.

## Endpoint identity and OpenAPI

- **Every public HTTP action MUST declare a non-empty `[EndpointName("...")]`.** Use `Microsoft.AspNetCore.Routing` if needed.
- Use `V{major}.{Resource}.{Operation}` for version-specific business actions and `{Resource}.{Operation}` for version-neutral operational actions. Each segment is PascalCase; omit the `Async` suffix.
- Names must be unique within the host and stable across internal refactoring. Do not reuse one name for distinct versioned operations. Prefer one explicitly named action per public operation/version when necessary to maintain unique names.
- Verify the generated OpenAPI `operationId` matches the endpoint naming convention. Swagger generators may require explicit configuration; do not assume `[EndpointName]` alone configures every generator.
- When using `CreatedAtRoute`, provide a matching named route (`Name` on the HTTP routing attribute) and ensure its name agrees with `[EndpointName]`; include the API version route value when required. Verify the Location header resolves to the new resource.
- Use `ActionResult<T>` for typed responses and `IActionResult` or `ActionResult` for bodyless responses as appropriate. Document actual success and error status codes and body types; do not advertise a response body that is not returned.
- Prefer this attribute order: HTTP method, version mapping (if needed), EndpointName, optional summary/description, authorization, content type constraints, response metadata. This is a readability convention, not execution ordering.

## API versioning

- Adopt URL-segment versioning for new business contracts (`/api/v1/...`). Do not mix versioning strategies without an explicit architectural decision.
- Health endpoints remain version-neutral and unprefixed (`/health/ready`, `/health/live` if implemented).
- Versioning is a target convention, not a claim that the required packages or configuration already exist. Inspect the host first. If `Asp.Versioning.Mvc` or `Asp.Versioning.Mvc.ApiExplorer` is missing, obtain approval before adding packages. Use Central Package Management.
- Once approved and configured, use `[ApiVersion("1.0")]`, `[Route("api/v{version:apiVersion}/...")]`, `UrlSegmentApiVersionReader`, `ReportApiVersions = true`, and explicit version selection. Use `[ApiVersionNeutral]` for operational controllers when the versioning library is installed. Do not add unresolved attributes or package references.
- Configure version-aware API Explorer and verify distinct OpenAPI documents with substituted versioned paths. Ensure routing and named link generation work for every supported version.
- Create a new major API version for breaking changes: removed or renamed fields/routes, changed types, newly required inputs, incompatible status codes or behavior, or incompatible pagination. Additive optional changes generally do not require a new version; check strict clients and generated SDKs.
- Keep supported old versions functional. Mark deprecation explicitly, publish migration guidance and an agreed sunset date; do not remove a version without approval.
- Version HTTP contracts and DTOs when necessary, not the entire service/domain/data stack. Share existing business services when semantics remain compatible.
- If versioning is not configured and a new business route is required, stop and ask before introducing a new versioning dependency or inconsistent route scheme.

## Security, reliability and observability

- Keep authorization at the HTTP boundary and enforce resource ownership and tenant isolation in the authorized business flow. Authentication and business authorization are currently pending; do not claim they exist or invent policy names. Flag protected operations that cannot be safely exposed yet.
- Do not catch broad exceptions per action, expose exception messages or stack traces, or log passwords, tokens or sensitive request bodies.
- Use async I/O end to end; no `.Result`, `.Wait()` or `Task.Run` to wrap I/O. Propagate cancellation; cancellation of HTTP does not imply reversal of committed business operations.
- Keep request logging, tracing, exception translation and rate limiting centralized. Audit sensitive mutations without recording secrets. Use idempotency and concurrency controls where business risk requires them; persistence and transaction design require approval when not established.
- Restrict health diagnostic details and access according to deployment policy; liveness must not depend on database connectivity. Do not add a new health action merely to satisfy this guide.

## Response semantics

| Status | Use |
| --- | --- |
| 200 | Successful request with response |
| 201 | Created resource; return Location where applicable |
| 202 | Accepted for processing, not completed |
| 204 | Success without body |
| 400 | Invalid request |
| 401 / 403 | Unauthenticated / authenticated but forbidden |
| 404 | Resource not found (or concealed according to policy) |
| 409 | Conflict with current resource state |
| 412 | Failed HTTP precondition, such as If-Match |
| 422 | Semantically invalid content if adopted by the shared error contract |
| 429 | Rate limit exceeded |
| 500 | Unexpected server error |
| 502 / 504 | Invalid upstream response / upstream timeout when acting as gateway |
| 503 | Service temporarily unavailable |

Use the existing `ValidateException` contract and shared mapping rules below. Problem Details (RFC 9457) is a possible future standard, not an authorization to replace the current error envelope. Ask before changing the error contract.

## Verification and agent workflow

1. Read the root `AGENTS.md`, applicable DTO/service rules, existing controller conventions and host configuration.
2. Identify the resource, operation, version, input sources, response schema and required authorization before writing code.
3. Inspect existing routes and endpoint names; preserve existing contracts and avoid collisions.
4. Implement the smallest change using existing services and DTOs. Do not invent infrastructure or add packages without approval. Stop and ask for transactional multi-service flows.
5. Build the affected project and run relevant existing tests when available. Verify routing, model binding, status codes, response bodies, authorization where implemented, cancellation propagation, and generated OpenAPI operation IDs.
6. Where test infrastructure exists, enforce endpoint naming via reflection and runtime `EndpointDataSource`; verify unique names, non-empty metadata, versioned routes and link generation. Use HTTP integration tests for routing and binding. Do not add test dependencies without approval.
7. Report changed files, contract changes, tests actually run, and unresolved blockers. Never claim unrun tests passed.

## Errors and status codes

- Services throw `ValidateException`. The host maps it to the correct HTTP status code with its `Errors` dictionary
  (field key, or `"request"`). Do not catch and remap it inside each action.
- The host maps `ValidateException` to HTTP 400. `GET /health/ready` is the only controller route in the
  current source. It checks database connectivity and returns `200` with a readiness response or `503` when the
  connection check returns false.
- Use correct codes for each case, e.g. `400` invalid input, `401/403` identity or permission, `404` missing target,
  `409` conflict/stale revision, `503` dependency unavailable. Document each one with `[ProducesResponseType]`.
- If the mapping needs a new case that is not clear, ask before choosing.

## Startup and composition

- `Program.cs` selects HTTP or task-completion mode and calls each library's registration extension. Register typed
  settings through `AddBaleInfra`. The host DI container owns the shared data source lifetime. Delegate command
  validation and execution to `Bale.Infra`.
- The browser deployment uses a shared HTTPS origin for the UI and API. The host has no CORS policy. If a browser
  client needs a separate origin, scope its policy to the required routes, origins, methods and headers.
- The HTTP host requires explicit allowed hosts. Outside `Development` it requires end-to-end HTTPS, emits HSTS,
  and permits the readiness action only from a direct loopback peer. Keep the health route off public ingress.
- Authentication and business authorization are pending. Until a scheme is wired, controller actions without
  explicit anonymous metadata are denied. Implement the approved authentication and resource authorization before
  exposing protected actions. Keep the explicit readiness exception and the host's bounded request budgets.
- `Hosting/AuthHttp.cs` configures MVC, Data Protection and authorization. `Hosting/DependencyInjection.cs` configures Swagger and registers `ITaskCompletion` with Scrutor as **Scoped**, using
  `publicOnly: false` to discover its internal implementation.
- `Bale.Service` owns its service scan. Call `AddBaleService()` to register business services.
- Call the registration extensions owned by Data and Infra. The health controller consumes Data's readiness contract and
  owns the HTTP status codes.
- `Hosting/HttpPipeline.cs` maps controllers and enables the Swagger UI and OpenAPI document when `Swagger:Enabled` is true.
- Packages: versions only in root `Directory.Packages.props`. No new NuGet package without approval.

## Done checklist

- [ ] Feature files are grouped under `Features/<Capability>/`. Shared HTTP and hosting files follow the folder rules.
- [ ] `[ApiController]` controller, no Minimal API, no business `if`s.
- [ ] Route and all `[ProducesResponseType]` codes documented.
- [ ] `CancellationToken` flows from action to every service call.
- [ ] Multi-service flow orchestrated here step by step; transaction needs asked.
- [ ] New services picked up by the Scrutor scan (no manual registration).
- [ ] Every HTTP action has a stable, unique, non-empty `[EndpointName]`.
- [ ] Route, HTTP verb and input sources follow the HTTP contract rules.
- [ ] Versioning is explicit for business contracts when configured; health remains version-neutral.
- [ ] No breaking changes to existing routes, DTOs or error envelopes without approval.
- [ ] OpenAPI operation IDs and response schemas match actual behavior.
- [ ] Resource ownership, sensitive data handling and authorization reviewed; pending security work disclosed.
- [ ] Relevant build/tests executed where available; blockers and unverified behavior reported.
