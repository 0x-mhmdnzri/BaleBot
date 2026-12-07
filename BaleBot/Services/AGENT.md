# Bale.Service — Business services

This module now compiles into the `BaleBot` library. References below to Scrutor, EF Core, and the original Web API host describe the template those components came from.

Owns business rules and data access for each operation. The global rules in the root [AGENTS.md](../../AGENTS.md)
always apply (model approval, ask-before-deciding, English naming, changed-files list).

## Placement and dependencies

- One folder per business capability under `Features/<Capability>/`. Shared base types go in `Primitives/`. Database
  readiness belongs to `Bale.Data`.
- References `Bale.Data` for entities and the `BaleDbContext` passed to `BaseService<TEntity>`. Never reference
  `Bale.WebApi`.
- Return response records from `Bale.Dto` or plain values. **Never return `IQueryable`** or tracked entities from a
  service.

## Service shape

- The assembly contains Scrutor registration, `BaseService<TEntity>`, and `ValidateException`.
- Put the interface at the top of the same file as its class. The interface is `public`. The class is `internal sealed`
  and implements it.
- `DependencyInjection.cs` owns the Scrutor scan for the Service assembly. It registers concrete classes ending in
  `Service`, including internal classes, as **Scoped** under matching interfaces. An interface matches `I` plus the
  class name, or starts with `I`, ends with `Service`, and names a prefix of the class after removing the initial `I`.
  Use Singleton only with explicit approval.
- A service that accesses entity data inherits `BaseService<TEntity>` and uses its protected `_db` (`DbSet<TEntity>`)
  for reads and writes. Pass `BaleDbContext` to the base constructor and keep context access inside the base class.
- **Do not inject a service into another service.** When a task needs two business services, the controller injects both
  and calls them step by step. Allowed dependencies: `BaleDbContext` for the base constructor, `ILogger<T>`, and
  framework abstractions.
- If an operation spans multiple services and needs atomicity or a transaction, **stop and ask**.
- Follow SOLID: one responsibility per service, small focused interfaces, depend on abstractions.
- Every async method takes a `CancellationToken` and passes it down to every EF Core call.

## Reading data

- Read operations use `AsNoTracking()`. Update/delete operations do not.
- Project with `Select` to only the fields the response needs. Never load whole entities for a read.
- Choose `TEntity` in `BaseService<TEntity>` as the starting point for the query. Consider both sides of the
  relationship and start from the entity whose `_db` returns the required rows with the fewest `LEFT JOIN`s. Preserve
  filtering and optional relationship semantics when choosing the starting entity.
- Use `Select` for related fields needed in the response. Use `Include` only when the operation needs to load related
  entities.
- Order by meaningful fields (e.g. `Name`, `CreatedAt desc`). Find them in the per-field `<summary>` comments on the
  entity.
- Filter before projection and before materializing. Never call `ToList()` before `Where()`.
- Use `Any()` instead of `Count() > 0`.
- If a filter or sort needs an index, **suggest it to the user**. Do not add it (index = model change).

## Paginated reads

- Start with `_db.AsNoTracking()` and apply required business and access filters before optional search and sorting.
- When the request supports global search, compute `ToContainsPattern(request.GlobalSearch)` once in a local variable.
  If it is non-null, add a `Where` clause with `EF.Functions.Like(column, pattern, LikeEscape)` for the searchable
  columns. Join those matches with `||` when any column can match.
- Apply `OrderBy` and finish with a unique tie-breaker, such as `ThenBy(x => x.Id)`, so rows with equal sort values
  keep a deterministic order across pages.
- Return `ToPagedAsync(ordered, selector, request, ct)` from `BaseService<TEntity>`. Project only the fields the response
  DTO needs and pass the original `PaginatedRequest` and cancellation token. The helper owns counting, `Skip`/`Take`,
  projection, and materialization.

```csharp
var pattern = ToContainsPattern(request.GlobalSearch);

var query = _db.AsNoTracking().Where(x => x.IsActive);
if (pattern is not null)
{
    query = query.Where(x =>
        EF.Functions.Like(x.Name, pattern, LikeEscape) ||
        EF.Functions.Like(x.Code, pattern, LikeEscape));
}

var ordered = query.OrderBy(x => x.Name).ThenBy(x => x.Id);

return await ToPagedAsync(ordered, x => new SampleListItem(x.Id, x.Name, x.Code), request, ct);
```

## Updating and deleting data

- Use `ExecuteUpdateAsync` / `ExecuteDeleteAsync` with a `Where` filter. Do not load entities and use change tracking
  for update/delete.
- Check the affected-row count. If it is `0` for a required target, throw `ValidateException`.

## Validation and errors

- For business or validation failures, throw `ValidateException`. Do not create other exception types for validation.
- Use the field key when the error belongs to one field (`ValidateException.Add("name", errorMessage)`). Without a key
  it defaults to `"request"`.
- Error messages come from the `ValidationMessages` resources in `Bale.Dto`. Do not hard-code message text.
- The WebApi layer maps the exception to the HTTP status code. Do not deal with HTTP in this layer.

```csharp
public class ValidateException : Exception
{
    public ValidateException(string message, string? field = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Errors = new Dictionary<string, List<string>> { [field ?? "request"] = [message] };
    }

    public ValidateException(Dictionary<string, List<string>> errors)
        : base("The request is invalid.")
    {
        Errors = errors;
    }

    public Dictionary<string, List<string>> Errors { get; }

    public static ValidateException Add(string key, string error) =>
        new(new Dictionary<string, List<string>> { { key, new List<string> { error } } });

    public static ValidateException Add(Dictionary<string, List<string>> errors) => new(errors);
}
```

If `ValidateException` does not exist in the solution yet, ask where to place it before creating it.

## Structured business logging

When adding or changing a business operation, identify its meaningful outcomes and add or update the corresponding
events in the same change. Each event should identify the operation, outcome, and affected record or actor when relevant.

- Inject `ILogger<T>` into the service that owns the event. Use a stable, named `EventId` with a fixed numeric ID and a
  constant message template. Give events distinct names, such as `record_status_changed`. Pass variable values as
  named template arguments. Reuse field names, types, and units across events and releases.
- Emit one `Information` event for a meaningful success, such as a state change or an export starting. For writes, log
  only after the change is persisted and any owning transaction commits. Use `Warning` for handled degradation or
  suspicious activity, `Error` for failures that require attention, and `Debug` for diagnostics that are off in production
  by default. Keep health checks, routine reads, internal steps, and per-row loops out of completion logs. Sample only
  high-volume success events when needed. Always retain errors and security events that this layer owns.
- Log security decisions owned by the service, including access denials, privilege changes, and security-sensitive
  validation failures. Use a stable reason code and, when useful, an allowlisted field name or count. Log routine
  validation rejections only when they have operational value. The HTTP boundary owns request summaries, HTTP metadata,
  and HTTP-specific security events such as rate limiting and CSRF failures.
- Log a failure once at the boundary that handles it. When the service handles a dependency failure, include the logical
  dependency name, elapsed time, and outcome when useful. Let propagated exceptions reach the boundary that handles
  them without logging a duplicate. Use an exception type and safe reason code in Service events. The owning error
  boundary may record a sanitized message and stack trace using approved redaction.
- Use allowlisted scalar fields such as `EventAction`, `EventCategory`, `EventOutcome`, an opaque entity or actor ID,
  `ReasonCode`, and `ElapsedMs`. Never log passwords, keys, tokens, session identifiers, authorization or cookie headers,
  connection strings, personal identifiers, raw exceptions, or full payloads. Prefer reason codes over user-supplied
  text. If external text is essential, bound its length, strip control characters, and keep it in a structured field.
- Reuse correlation context from the entry point. Request, trace, and span IDs, UTC timestamps, service and instance
  metadata, central redaction, and single-line JSON formatting for collectors belong to the host and logging pipeline.
  Keep identifiers in event fields and use bounded values for collector labels. Use metrics for aggregate rates and
  latency. When an ECS formatter maps `ElapsedMs` to `event.duration`, convert milliseconds to nanoseconds.
  [ECS event fields](https://www.elastic.co/docs/reference/ecs/ecs-event)

```csharp
private static readonly EventId RecordStatusChanged = new(2100, "record_status_changed");

// Emit after the status change is persisted and any owning transaction has committed.
logger.LogInformation(RecordStatusChanged,
    "record_status_changed {EventAction} {EventCategory} {EventOutcome} {RecordId}",
    "change_status", "record", "success", recordId);
```

## Done checklist

- [ ] Public interface and internal sealed implementation in the same file. Names match the Scrutor convention.
- [ ] No service injected into another service.
- [ ] Entity access uses `BaseService<TEntity>._db`. The query starts from the entity that needs the fewest `LEFT JOIN`s
  while preserving the required results.
- [ ] `CancellationToken` passed to every EF call.
- [ ] Reads: `AsNoTracking` + DTO projection + deterministic order.
- [ ] Paginated reads apply filters before sorting, use `ToContainsPattern` and `LikeEscape` for global search when
  supported, end with a unique tie-breaker, and call `ToPagedAsync` with the request and cancellation token.
- [ ] Writes: `ExecuteUpdate`/`ExecuteDelete`; failures throw `ValidateException`.
- [ ] No `IQueryable` returned; no entity changes without approval; index needs suggested to the user.
- [ ] New or changed operations cover meaningful success, failure, and security outcomes they own. Verify the event name,
  level, outcome, and safe field types. Confirm success is emitted after persistence and failures are recorded once.
