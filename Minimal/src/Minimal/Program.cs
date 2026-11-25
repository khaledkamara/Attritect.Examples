// The whole app: one entity, one page model (Todos.cs) and these lines.
using System.Security.Claims;
using Minimal;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TodoDb>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services
    .AddCrudEngine(o => o.AddPagesFrom(typeof(TodoModel).Assembly))
    .UseEntityFrameworkCore<TodoDb>()
    .AddHttpApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<TodoDb>().Database.EnsureCreated();   // demo: no migrations

// DEMO ONLY: everyone is signed in with every page permission. Use real authentication in a real app;
// the engine reads "permission" claims such as crud:todos:view or crud:*.
if (!app.Environment.IsProduction())
{
    app.Use((context, next) =>
    {
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "demo"), new Claim("permission", "crud:*")], "Demo"));
        return next(context);
    });
}

app.MapCrudEngine();   // /api/crud/todos (list, get, create, update, delete), /schema, /pages, ...

app.Run();

/// <summary>Exposed for the smoke test.</summary>
public partial class Program;
