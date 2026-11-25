# Minimal quickstart

One project, one table, a full CRUD API: list with search, sort and paging, get, create, update,
delete, validation (required, length, unique), and a schema a UI can render from.

```
Minimal/
  src/Minimal/
    Todos.cs      # the Todo entity, the TodoModel page (attributes), the DbContext
    Program.cs    # AddCrudEngine + UseEntityFrameworkCore + AddHttpApi, MapCrudEngine
  tests/Minimal.Tests/   # a smoke test of everything below
```

## Run it

```powershell
dotnet run --project Minimal/src/Minimal
```

The app creates `todos.db` (SQLite) on first run. Outside Production every request is signed in as a
demo user with every page permission (`crud:*`); replace that with real authentication in a real app.

```powershell
# create (priority is an enum: 1 Low, 2 Normal, 3 Very high)
Invoke-RestMethod http://localhost:5190/api/crud/todos -Method Post -ContentType application/json -Body '{"title":"Write docs","priority":3,"due":"2026-12-01"}'

# search, sort, page
Invoke-RestMethod 'http://localhost:5190/api/crud/todos?f.title=docs&f.priority=3&sort=due:desc&page=1&size=20'

# what a UI needs: columns, search inputs, form fields (enum choices with labels), permissions
Invoke-RestMethod http://localhost:5190/api/crud/todos/schema
```

## What made it work

```csharp
[CrudPage("todos", Entity = typeof(Todo), Title = "To-dos", ItemTitle = "To-do", DefaultSort = "Due")]
public class TodoModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains), Field, Required, MaxLength(100), Unique]
    public string Title { get; set; } = "";

    [Grid, Search(Op.Eq), Field]
    public Priority Priority { get; set; }
    // ...
}
```

`[Grid]` puts a property in the list, `[Search]` makes it a filter, `[Field]` puts it in the form.
Next steps: the [guides](../../ArchitectureEngine/docs/README.md) and the `CleanArchitecture` example
(layers, multi-tenancy, events, soft delete, row and field access).
