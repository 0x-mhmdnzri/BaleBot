# Bale.Data — DbContext, entities, schema

This module now compiles into the `BaleBot` library and owns the SQLite state under `Storage/`. The EF Core and PostgreSQL rules below describe the original template. The model approval rule applies to this module.

Owns the EF Core `BaleDbContext`, entity classes with attribute mappings and EF Core migrations. The
global rules in the root [AGENTS.md](../../AGENTS.md) always apply.

## Do-not-touch

- **Never change the model (entity) layer without the user's explicit permission**: no new entity, field, attribute,
  rename, relation or index. If a task seems to need one, stop and ask.
- No migrations and no new NuGet packages without permission.

## Placement

- `Data/BaleDbContext.cs` — the DbContext. It contains only `DbSet<T>` properties.
- Entities: one class per file, grouped by capability.
- `Migrations/` owns the approved EF Core migrations, migration metadata and model snapshot.
- `DependencyInjection.cs` creates the shared `NpgsqlDataSource` from `ConnectionStrings:BaleDb` and registers
  `BaleDbContext` and database readiness as Scoped. The host DI container disposes the data source. EF and Infra
  logging resolve the same instance.
- `Data/DatabaseReadinessService.cs` owns the EF Core connectivity probe. The host owns its HTTP response.
- The connectivity probe checks whether EF can connect. Verify tables and constraints separately.

## Database migrations

- Apply schema and deployment data changes exclusively through approved EF Core migrations.
- Name each migration in PascalCase after its intent. Keep the migration, generated metadata and model snapshot together.
- Use typed migration operations. Do not commit standalone SQL scripts, add a parallel schema directory,
  or apply schema changes through ad hoc SQL or application startup.
- Apply migrations as an explicit deployment step using EF Core migration history and a schema-owner identity.
  Review the forward and rollback operations and verify the result against a disposable PostgreSQL database.
  For a database changed outside migration history, verify the existing schema and obtain approval for baselining.

## Entity mapping

- **Do not write `modelBuilder` / Fluent API configs in the DbContext** (`OnModelCreating` stays empty of mapping). It
  makes the class messy.
- Map with attributes on each entity class and each property: `[Table]`, `[Key]`, `[Column]`, `[Required]`,
  `[MaxLength]`, `[ForeignKey]`, `[InverseProperty]`, `[Index]`, `[PrimaryKey]` for composite keys, and `[Precision]`.
- If a mapping cannot be expressed with attributes, **stop and ask**.
- Every entity class and every property has an English `/// <summary>` that explains its meaning. Services use these
  comments to choose meaningful sort fields (e.g. `Name`, `CreatedAt`), so state when a field is a natural display/sort
  field.
- Enums and constants used by entities come from `Bale.Data.Static`.

## No business logic

- Entities are plain data holders: properties and navigations only. No methods with behavior, no validation logic, no
  DDD-style domain behavior.
- Business rules belong in `Bale.Service`.

## Indexes

- If a query filter or sort needs an index, suggest it to the user. Adding `[Index]` is a model change and needs
  permission.

## Done checklist

- [ ] No entity/schema change without explicit approval.
- [ ] Database changes use an EF Core migration with a meaningful name and a matching model snapshot.
- [ ] Mapping only by attributes; no `modelBuilder` config.
- [ ] `<summary>` on every entity and property.
- [ ] No behavior in entities.
