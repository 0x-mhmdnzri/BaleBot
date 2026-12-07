# Bale.Data.Static — Enums and constants

Owns static data definitions: enums and constants shared by entities, services and DTOs. The global rules in the
root [AGENTS.md](../../../AGENTS.md) always apply.

## Approval rule

- This project is part of the model. **Do not add, rename, remove or renumber an enum member or constant without the
  user's explicit permission.** Stored values depend on these numbers.

## Rules

- Only enums, constants and static read-only values. No services, no EF Core, no business logic, no dependency on other
  Bale projects.
- One type per file, named after the type. Namespace `Bale.Data.Static`.
- Give every enum member an explicit numeric value. Never rely on implicit ordering.
- Add an English `/// <summary>` to every enum, member and constant.
- Compare explicit enum members. Give their numeric order meaning only when the contract defines it.

The assembly currently has no enum or constant definitions.
