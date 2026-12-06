namespace CustomBuilds.Application.Contracts.Transactions;

public interface IUnitOfWork<TContext> where TContext : class
{
    bool HasActiveTransaction { get; }

    Task Begin(
        Func<CancellationToken, Task> operation,
        CancellationToken ct = default);

    Task Commit(CancellationToken ct = default);
    Task Rollback(CancellationToken ct = default);
}
