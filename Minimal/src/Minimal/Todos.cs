using System.ComponentModel.DataAnnotations;
using ArchitectureEngine.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Minimal;

/// <summary>Shown as a drop-down; the API sends and accepts the numbers.</summary>
public enum Priority
{
    Low = 1,
    Normal = 2,
    [Display(Name = "Very high")] High = 3,
}

/// <summary>The table.</summary>
public class Todo
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public Priority Priority { get; set; } = Priority.Normal;
    public DateOnly? Due { get; set; }
    public bool Done { get; set; }
}

/// <summary>The page: what the grid, search and form show. This class is the whole CRUD API.</summary>
[CrudPage("todos", Entity = typeof(Todo), Title = "To-dos", ItemTitle = "To-do", DefaultSort = "Due")]
public class TodoModel
{
    public int Id { get; set; }

    [Grid(Sortable = true), Search(Op.Contains), Field, Required, MaxLength(100), Unique]
    public string Title { get; set; } = "";

    [Grid, Search(Op.Eq), Field]
    public Priority Priority { get; set; }

    [Grid(Sortable = true), Search(Op.Between), Field]
    public DateOnly? Due { get; set; }

    [Grid, Search(Op.Eq), Field]
    public bool Done { get; set; }
}

/// <summary>A plain EF Core context.</summary>
public class TodoDb(DbContextOptions<TodoDb> options) : DbContext(options)
{
    public DbSet<Todo> Todos => Set<Todo>();
}
