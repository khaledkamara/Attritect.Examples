# ArchitectureEngine Examples

Example applications built on **ArchitectureEngine**, the attribute-driven CRUD engine for .NET 10.

Every example consumes the engine **only as NuGet packages**, exactly as a real user would. The engine
source lives in the separate `ArchitectureEngine` repo.

## Examples

| Example | Status | What it shows |
|---|---|---|
| **`CleanArchitecture/`** (main) | working (phase 5c): Blazor admin UI at `/admin` (pro renderer) in English and Arabic (RTL, Hijri dates); audit with History / Deleted items / restore (pro); Excel/CSV export, print and import (pro); Courses implement `IFullAudited` (soft delete + created/modified/deleted at and by, shown in the grid), Cities hard delete; Nationalities (shared + tenant rows), Cities (tenant, rules in `CityEvents`), Packages → Package courses (master-detail, Courses as a lookup, computed counts), Package overview (reads a SQL view: CQRS); optional tenant databases via `TenantDatabases` settings (dedicated + shared); audit handler for every page; one service override; demo sign-in | The reference example: Domain / Application / Infrastructure / Api, code-first EF Core, multi-tenancy, architecture tests |
| `DatabaseFirst/` | working (phase 3): same Packages → Courses pages over entities **scaffolded** from `db/schema.sql` ([README](DatabaseFirst/README.md)) | Same four layers, starting from an existing database (`db/schema.sql` → scaffold) |
| `Minimal/` | working: one project, one `[CrudPage]` class over a SQLite table, demo sign-in ([README](Minimal/README.md)) | The quickstart: a working CRUD API in about 5 minutes, for docs and demos |

More examples are added as needed. Each one has its own `.slnx` and pins an engine version.

## Main example: Clean Architecture

```
CleanArchitecture/
  CleanArchitecture.slnx
  src/
    SampleApp.Domain/          # entities only, references only ArchitectureEngine.Contracts (interfaces, no logic)
    SampleApp.Application/     # [CrudPage] page models, hooks, validators, use cases
                               #   → references Domain + ArchitectureEngine.Abstractions
                               #     (+ .Core for service overrides; never EF/ASP.NET)
    SampleApp.Infrastructure/  # DbContext, EF configurations, migrations (no ASP.NET Core)
                               #   → + ArchitectureEngine.EntityFrameworkCore
    SampleApp.Api/             # composition root: auth, HTTP tenant resolver,
                               #   AddCrudEngine(), MapCrudEngine()
                               #   → + ArchitectureEngine.AspNetCore
  tests/
    SampleApp.ArchitectureTests/   # fails the build if a layer rule is broken
    SampleApp.IntegrationTests/    # pages end to end, cross-tenant leak suite
```

Sample pages: Nationality, City (lookups), Package → Program (master-detail, computed `CanDelete`).

## Building

Requires the .NET 10 SDK (pinned in `global.json`). The engine repo (and, for the
Blazor UI, the private `ArchitectureEngine.Pro` repo) must be siblings in the same folder.

```powershell
./build.ps1 -WithEngine -WithPro   # pack the engine and pro packages, then restore, build and test every example
./build.ps1                        # examples only, using the packages already in the local feeds
```

`nuget.config` points at `../ArchitectureEngine/artifacts/packages` (routing `ArchitectureEngine.*`)
and `../ArchitectureEngine.Pro/artifacts/packages` (routing `ArchitectureEngine.Pro.*`). Everything else comes from nuget.org. When the engine is published to a
NuGet server, only that source line changes.

Run the main example:

```powershell
dotnet run --project CleanArchitecture/src/SampleApp.Api -- --urls http://localhost:5180
```

Open `http://localhost:5180/admin`. The sidebar picks a demo user (tenant 1, tenant 2, viewer, clerk, admin)
and a language (English / العربية); every page is rendered from its schema with no per-page markup.
The **clerk** (carol) has no permission claims at all: her rights come from the "Clerk" role in the database
(view cities, manage courses). Sign in as **admin** and open Security → Roles → Permissions to change them.
Translations are in `SampleApp.Application/Localization/SharedResource.ar.resx`.

Every engine endpoint needs a signed-in user. Outside Production the example accepts **demo sign-in
headers** (never use these in a real app):

| Header | Example | Meaning |
|---|---|---|
| `X-Demo-User` | `alice` | signs in (no header = anonymous → 401) |
| `X-Demo-Permissions` | `crud:*` or `crud:cities:view` | permission claims |
| `X-Demo-Tenants` | `1` or `1,2` | tenant memberships |
| `X-Tenant` | `2` | active tenant, when the user has several |
| `X-Demo-Roles` | `admin` | `admin` is the host role (sees all tenants, edits shared data) |

Nationalities are **shared + tenant rows** (admin maintains the shared list; tenants add their own).
Cities belong to one tenant.

Then try (with the headers above):
- `GET /api/crud/pages`: the pages
- `GET /api/crud/cities?f.population.from=1000&sort=name:desc`: search, sort, paging
- `POST /api/crud/nationalities` with `{"name":"  Saudi   Arabia "}`: saved as "Saudi Arabia" by `NationalityService` (one overridden method)
- `DELETE /api/crud/cities/{id}` on a capital: 409 from `CityEvents.OnDeletingAsync` (a page event)
- `/openapi/v1.json`: every page in the OpenAPI document
