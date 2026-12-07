# Bale.Infra — Cross-cutting infrastructure

This module now compiles into the `BaleBot` library and owns the HTTP clients under `Clients/`. The Serilog, PostgreSQL, and Web API rules below describe the original template.

Owns code that any layer may use: helpers, static extension classes, and logging (Serilog with its PostgreSQL sink). The
global rules in the root [AGENTS.md](../../AGENTS.md) always apply.

## Placement and dependencies

- Group by concern: `Logging/`, `Extensions/`, `Helpers/`, ...
- Keep this project a leaf: do not reference `Bale.Service`, `Bale.Data`, `Bale.Dto` or `Bale.WebApi`. This
  avoids reference cycles, so every layer can use it.
- `Logging/LoggingRegistration.cs` exposes `AddBaleLogging`. It resolves the shared `NpgsqlDataSource` from DI. The
  host chooses whether log persistence is required.
- No new NuGet package without approval. Versions live in root `Directory.Packages.props`.

## Typed configuration

- For every top-level configuration key in `Bale.WebApi/appsettings.json` or `appsettings.Development.json`, define a
  public sealed `<KeyName>Setting` class under `Settings/`. Use one class per key. Bind nested fields to properties of
  the corresponding class. For a scalar key, bind the value to a property of its class.
- Register and bind each class in `AddBaleInfra` in `DependencyInjection.cs`. The host passes its combined
  `IConfiguration`, so the environment and secret providers can override JSON. Validate required settings at startup.
- Inject `IOptions<TSetting>` through the constructor and read `.Value`. A DI registration factory may resolve the same
  options when it constructs an infrastructure dependency. Keep configuration key lookups in the binder.
- `CorsSetting.AllowedOrigins` defaults to an empty list. Registering these options does not configure CORS. Inject
  database passwords and certificate paths through deployment configuration and keep secrets out of logs.

## Helpers and extensions

- Put only generic, reusable code here: `static` classes with extension methods or pure helper functions (string
  normalization, date/time conversion, etc.).
- No business rules, no entity knowledge, no capability-specific code. If a helper is used by only one feature, keep it
  in that feature.
- Pure and stateless. Pass dependencies as parameters instead of keeping static mutable state.
- A class that needs DI implements a marker interface so the host's Scrutor scan registers it (**Scoped** by default;
  Singleton only with approval), as `ITaskCompletion` does.

## Logging (Serilog)

- `Logging/LoggingRegistration.cs` reads runtime log levels and sinks from `Serilog` in appsettings and accepts events
  from `Bale.*` categories. The default runtime sink is the console. `Serilog:PostgreSqlEnabled` opts runtime logs
  into `public.app_logs`. `Serilog:CreatePostgreSqlTable` allows the sink to create the table on its first write in
  Development. The task-completion CLI uses the PostgreSQL audit sink independently of this setting.
- A log row holds ID, UTC time, level, event name and a short message, plus trace ID and task key when present.
- The current sink writes synchronously with a two-second command timeout. The readiness probe checks connectivity
  without a per-request application log.
- `TaskCompletion` records a dev-task `TaskCompleted` event with a unique key. Its PostgreSQL write failure **is**
  reported to the caller (`requirePersistence`).
- `Logging/TaskCompletionCommand.cs` owns CLI argument validation, the logging scope, and exit codes. The host selects
  the mode and returns code `2` for invalid arguments. The command returns `0` for confirmed persistence and `1` for a
  PostgreSQL or timeout failure.
- Task completion uses `ON CONFLICT (task_key) DO NOTHING` and needs a matching unique database constraint. The
  Development bootstrap creates that constraint with the table. Outside Development, provision the table and constraint
  before enabling PostgreSQL logging.
- Never log request bodies, personal data, tokens, passwords, connection strings or raw exception details.
