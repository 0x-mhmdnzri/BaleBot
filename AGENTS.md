# AGENTS.md

Read [agent.md](./agent.md) for the project workflow and skill selection. Consult the relevant section of [memory.md](./memory.md) for domain decisions and verified project state.

Use the source tree to establish current behavior and the product documents to establish expected behavior. Treat sample code, demo assumptions, and proposed API or data designs as references for implementation. Record verified implementation gaps in [memory.md](./memory.md).

For module relationships, follow the Graphify workflow in [memory.md](./memory.md#graphify). Start with a focused graph query and verify the relevant edges against the source.

**Layer rules live in each project's `AGENT.md`.** Before editing a project, read only that project's file (see the table in section 4). This file holds only the rules that apply everywhere.

## 0. Do-not-touch (most important rule)

- **Never change anything in the model (entity) layer without my explicit permission.** This covers `Bale.Data` entities and `Bale.Data.Static` enums/constants.
- If a task seems to require a model change (new field, attribute, rename, index, etc.), stop and ask first.
- If a rule conflicts with another rule or with the task, stop and ask. Do not decide on your own.
- Do not add new NuGet packages and do not create migrations without my permission.
- Do not do unrelated refactors. Change only the files the task requires.

## 1. Ask before deciding

Stop and ask me (do not choose yourself) when:

- an operation spans multiple services and needs atomicity or a transaction,
- an entity mapping cannot be expressed with attributes,
- two rules conflict with each other or with the task.

## 2. Conventions

- Code, comments, and naming are in English.
- Declare all Bale enums in `src/Infrastructure/Bale.Data.Static/` under the `Bale.Data.Static` namespace. Other projects use those definitions.
- At the end of every task, list the files you changed.

## 3. Vertical slice: which layer gets what

For one feature, touch the layers in this order and follow each layer's `AGENT.md`:

1. `Bale.Dto` — request record (validated) and response record.
2. `Bale.Service` — public `I<Name>Service` interface and matching `internal sealed` class with the business rules and EF queries.
3. `Bale.WebApi` — thin controller that calls the services step by step.
4. `Bale.Data` / `Bale.Data.Static` — only with explicit approval (rule 0).

## 4. Solution layout

| Location | Responsibility | Layer rules |
|---|---|---|
| `Properties/` | Solution-level tooling settings. Web API launch profiles live under the host's own `Properties/` folder. | — |
| `src/Core/Bale.Service/` | Business services and their same-file interfaces. Follow the layer's Scrutor naming conventions for scoped discovery. | [AGENT.md](src/Core/Bale.Service/AGENT.md) |
| `src/Hosts/Bale.WebApi/` | Controllers, composition root, HTTP configuration and Swagger. | [AGENT.md](src/Hosts/Bale.WebApi/AGENT.md) |
| `src/Infrastructure/Bale.Data.Static/` | Static data definitions, such as enums and constants, subject to the model approval rule. | [AGENT.md](src/Infrastructure/Bale.Data.Static/AGENT.md) |
| `src/Infrastructure/Bale.Data/` | EF Core DbContext, entities with attribute mappings and named EF Core migrations. | [AGENT.md](src/Infrastructure/Bale.Data/AGENT.md) |
| `src/Infrastructure/Bale.Dto/` | Request and response records and validation resources. | [AGENT.md](src/Infrastructure/Bale.Dto/AGENT.md) |
| `src/Infrastructure/Bale.Infra/` | Cross-cutting infrastructure such as helpers, extensions, Serilog and its PostgreSQL sink. | [AGENT.md](src/Infrastructure/Bale.Infra/AGENT.md) |
| `tests/` | Test projects for the corresponding components. | — |

- Keep one executable host, `Bale.WebApi`. Within a project, group feature code by capability when needed. The host composes the libraries, and the service project can use the data project. Library projects must never reference the host.
- Keep common build settings in root `Directory.Build.props`. Set `ManagePackageVersionsCentrally` to `true` in every project and declare approved package versions in root `Directory.Packages.props`. Project `PackageReference` entries omit the version.
