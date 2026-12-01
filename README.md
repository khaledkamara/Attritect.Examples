# Attritect Examples

Example apps for [Attritect](https://github.com/khaledkamara/Attritect), the architecture engine for
attribute-driven .NET apps. Each one uses the engine only as NuGet packages, the way your own app would.

| Example | Time | Packages | What it shows |
|---|---|---|---|
| [**Minimal**](Minimal/README.md) | 5 minutes | Free | One project, one `[CrudPage]` class over a SQLite table: a full CRUD API. **Start here.** |
| [**DatabaseFirst**](DatabaseFirst/README.md) | 15 minutes | Free | Four layers over an existing database: entities scaffolded from `db/schema.sql`, page models written by hand |
| [**CleanArchitecture**](#clean-architecture) | 30 minutes | Free + **Pro** | The full reference app: layers, multi-tenancy, permissions, events, master-detail, the Blazor admin UI, audit, import/export |

## Start here: Minimal

Needs the .NET 10 SDK.

```powershell
dotnet run --project Minimal/src/Minimal
```

Then create a todo and search for it:

```powershell
Invoke-RestMethod http://localhost:5190/api/crud/todos -Method Post -ContentType application/json -Body '{"title":"Write docs","priority":3}'
Invoke-RestMethod 'http://localhost:5190/api/crud/todos?f.title=docs&sort=title:asc'
```

The whole app is two files: `Todos.cs` (the entity, the page model and the DbContext) and `Program.cs`.
More calls are in the [Minimal README](Minimal/README.md).

## Clean Architecture

> **Needs Attritect Pro.** This example uses the Pro packages (Blazor admin UI, audit, import/export), which
> are not public yet. Until they are, it builds only with access to them. The other two examples need only the
> free packages.

```
CleanArchitecture/
  src/
    SampleApp.Domain/          entities; references only Attritect.Contracts (interfaces)
    SampleApp.Application/     [CrudPage] page models, page events, service overrides
    SampleApp.Infrastructure/  DbContext, EF configurations, migrations
    SampleApp.Api/             the host: sign-in, tenant from the request, AddCrudEngine(), MapCrudEngine()
  tests/
    SampleApp.ArchitectureTests/   fail the build if a layer rule is broken
    SampleApp.IntegrationTests/    every page end to end, plus a cross-tenant leak suite
```

What to look at:

| Page | Shows |
|---|---|
| Nationalities | Shared rows from the host plus each tenant's own; one overridden service method trims names |
| Cities | Rows per tenant; a page event (`CityEvents`) refuses to delete a capital (409) |
| Courses | `IFullAudited`: soft delete, and created/modified/deleted at and by in the grid |
| Packages → Package courses | Master-detail, Courses as a lookup, computed counts |
| Package overview | A page that reads from a SQL view (separate read model) |

Run it:

```powershell
dotnet run --project CleanArchitecture/src/SampleApp.Api -- --urls http://localhost:5180
```

Open http://localhost:5180/admin. The sidebar switches the demo user (tenant 1, tenant 2, viewer, clerk, admin)
and the language (English or Arabic, right to left). Every screen is drawn from the page schema, with no
per-page markup. The **clerk** has no permission claims: their rights come from the "Clerk" role in the
database. Sign in as **admin** and open Security → Roles to change them.

### Calling the API directly

Outside Production the examples accept **demo sign-in headers**. Never use these in a real app.

| Header | Example | Meaning |
|---|---|---|
| `X-Demo-User` | `alice` | Signs in (no header: 401) |
| `X-Demo-Permissions` | `crud:*` or `crud:cities:view` | Permission claims |
| `X-Demo-Tenants` | `1` or `1,2` | Tenant memberships |
| `X-Tenant` | `2` | The active tenant, when the user has several |
| `X-Demo-Roles` | `admin` | The host role: sees every tenant, edits shared data |

Try:

- `GET /api/crud/pages`: the pages this user may see
- `GET /api/crud/cities?f.population.from=1000&sort=name:desc`: search, sort, paging
- `POST /api/crud/nationalities` with `{"name":"  Saudi   Arabia "}`: saved as "Saudi Arabia"
- `DELETE /api/crud/cities/{id}` on a capital: 409 from the page event
- `/openapi/v1.json`: every page in the OpenAPI document

## AI-ready

This repository includes the Attritect AI kit: `AGENTS.md` (rules for every AI tool) and skills in `.claude/skills/`.
Ask your assistant to "add a CRUD page for …" and it follows them.

## Building

Requires the .NET 10 SDK (pinned in `global.json`).

Until Attritect is on NuGet, the packages come from local folders: `nuget.config` reads
`../Attritect/artifacts/packages` (and `../Attritect.Pro/artifacts/packages` for Pro). Clone the
[Attritect](https://github.com/khaledkamara/Attritect) repo next to this one, then:

```powershell
./build.ps1 -WithEngine   # pack the engine, then build and test the examples
./build.ps1               # examples only, with the packages already packed
```

With Pro access, `./build.ps1 -WithEngine -WithPro` packs both and builds every example.

## License

[MIT](LICENSE).
