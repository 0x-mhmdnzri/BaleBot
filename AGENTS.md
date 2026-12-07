# AGENTS.md

Read [agent.md](./agent.md) for the project workflow and skill selection. Consult the relevant section of [memory.md](./memory.md) for domain decisions and verified project state.

Use the source tree to establish current behavior and the product documents to establish expected behavior. Treat sample code, demo assumptions, and proposed API or data designs as references for implementation. Record verified implementation gaps in [memory.md](./memory.md).

For module relationships, follow the Graphify workflow in [memory.md](./memory.md#graphify). Start with a focused graph query and verify the relevant edges against the source.

**Layer rules live in the relevant `AGENT.md`.** Before editing a project or a library module, read its file (see the table in section 4).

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
- Declare all Bale enums in `BaleBot/Data/Static/` under the `Bale.Data.Static` namespace. Other modules use those definitions.
- At the end of every task, list the files you changed.

## 3. Vertical slice: which layer gets what

For one feature, touch the layers in this order and follow each layer's `AGENT.md`:

1. `BaleBot/Contracts` — request record (validated) and response record.
2. `BaleBot/Services` — business rules and storage orchestration.
3. `BaleBot/MiniApp` or `Bale.Console` — thin HTTP endpoints or console commands that call the services.
4. `BaleBot/Data`, including `BaleBot/Data/Static` — model changes require explicit approval (rule 0).

## 4. Solution layout

| Location | Responsibility | Layer rules |
|---|---|---|
| `BaleBot/` | Packable library, package metadata and consumer README. | — |
| `BaleBot/Contracts/` | Request and response records, API catalog and validation resources. | [AGENT.md](BaleBot/Contracts/AGENT.md) |
| `BaleBot/Services/` | Update processing, payment workflows, and Mini App signature validation. | [AGENT.md](BaleBot/Services/AGENT.md) |
| `BaleBot/Data/` | SQLite-backed state, queues and ledger. | [AGENT.md](BaleBot/Data/AGENT.md) |
| `BaleBot/Data/Static/` | Model enums and constants, subject to the model approval rule. | [AGENT.md](BaleBot/Data/Static/AGENT.md) |
| `BaleBot/Transport/` | HTTP clients for Bot, Business and Safir. | [AGENT.md](BaleBot/Transport/AGENT.md) |
| `BaleBot/MiniApp/` | Shared hosting, Mini App assets, and webhook endpoints. | [AGENT.md](BaleBot/MiniApp/AGENT.md) |
| `Bale.Console/` | Console entry point and workbench. | [AGENT.md](Bale.Console/AGENT.md) |
| `Bale.MiniAppHost/` | Standalone ASP.NET Core entry point. | [AGENT.md](Bale.MiniAppHost/AGENT.md) |
| `Bale.Tests/` | Contract, integration and browser tests. | — |

- Keep both executable entry points under the Samples solution folder. Both consume `BaleBot`. Keep host references out of the library, and group library code by capability.
- Keep common build settings in root `Directory.Build.props`. Set `ManagePackageVersionsCentrally` to `true` in every project and declare approved package versions in root `Directory.Packages.props`. Project `PackageReference` entries omit the version.
