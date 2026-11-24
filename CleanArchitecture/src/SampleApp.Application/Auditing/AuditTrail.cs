using System.Collections.Concurrent;
using ArchitectureEngine.Abstractions;

namespace SampleApp.Application.Auditing;

/// <summary>One audit entry.</summary>
public sealed record AuditEntry(DateTimeOffset At, string Page, string Action, object? Id);

/// <summary>Demo audit store (in memory). A real app would write to a table or a log sink.</summary>
public sealed class AuditTrail
{
    private readonly ConcurrentQueue<AuditEntry> _entries = new();

    public IReadOnlyList<AuditEntry> Entries => [.. _entries];

    public void Add(AuditEntry entry) => _entries.Enqueue(entry);
}

/// <summary>
/// One handler for EVERY page: records creates, updates and deletes. Runs after commit, so an audit
/// failure never undoes the user's save. Found automatically.
/// </summary>
public sealed class AuditHandler(AuditTrail trail, TimeProvider clock)
    : ICrudEventHandler<ICreated>, ICrudEventHandler<IUpdated>, ICrudEventHandler<IDeleted>
{
    public Task HandleAsync(ICreated e, CancellationToken cancellationToken) => Record(e, "created");

    public Task HandleAsync(IUpdated e, CancellationToken cancellationToken) => Record(e, "updated");

    public Task HandleAsync(IDeleted e, CancellationToken cancellationToken) => Record(e, "deleted");

    private Task Record(IPageEvent e, string action)
    {
        trail.Add(new AuditEntry(clock.GetUtcNow(), e.Page, action, e.Id));
        return Task.CompletedTask;
    }
}
