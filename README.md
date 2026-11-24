# ArchitectureEngine Examples

Example applications built on **ArchitectureEngine**, the attribute-driven CRUD engine for .NET 10.

Every example consumes the engine **only as NuGet packages**, exactly as a real user would. The engine
source lives in the separate `ArchitectureEngine` repo.

## Examples

| Example | Status | What it shows |
|---|---|---|
| **`CleanArchitecture/`** (main) | planned, phase 0 | The reference example: Domain / Application / Infrastructure / Api, code-first EF Core, multi-tenancy, architecture tests |
| `DatabaseFirst/` | planned, phase 3 | Same four layers, starting from an existing database (`db/schema.sql` → scaffold) |
| `Minimal/` | idea | A single-project quickstart: a working CRUD API in about 5 minutes, for docs and demos |

More examples are added as needed. Each one has its own `.slnx` and pins an engine version.

## Main example: Clean Architecture

```
CleanArchitecture/
  CleanArchitecture.slnx
  src/
    SampleApp.Domain/          # entities only, references NOTHING (not even the engine)
    SampleApp.Application/     # [CrudPage] page models, hooks, validators, use cases
                               #   → references Domain + ArchitectureEngine.Abstractions only
    SampleApp.Infrastructure/  # DbContext, EF configurations, migrations, tenant resolver
                               #   → + ArchitectureEngine.EntityFrameworkCore
    SampleApp.Api/             # composition root: AddCrudEngine(), MapCrudEngine(), auth
                               #   → + ArchitectureEngine.AspNetCore
  tests/
    SampleApp.ArchitectureTests/   # fails the build if a layer rule is broken
    SampleApp.IntegrationTests/    # pages end to end, cross-tenant leak suite
```

Sample pages: Nationality, City (lookups), Package → Program (master-detail, computed `CanDelete`).

## Getting the engine packages (development)

Until the engine is published to a NuGet server:

1. In the `ArchitectureEngine` repo, run `./build.ps1`. It packs the packages into `artifacts/packages`.
2. The `nuget.config` here points at `../ArchitectureEngine/artifacts/packages` (both repos are
   siblings under the same folder). To use another location, set the `ARCHENGINE_FEED` environment variable.
3. Open any example's `.slnx` and build.
