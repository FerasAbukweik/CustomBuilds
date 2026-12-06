using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Utilities.Transactions;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Infrastructure.Transactions;

public sealed class EfUnitOfWork<TContext>(
    TContext db,
    StoreCommitCallbacks? callbacks = null) : IUnitOfWork<TContext> where TContext : DbContext
{
    public bool HasActiveTransaction => db.Database.CurrentTransaction is not null;

    public Task Begin(
        Func<CancellationToken, Task> operation,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async token =>
        {
            await db.Database.BeginTransactionAsync(token);
            try
            {
                await operation(token);
            }
            finally
            {
                // Exceptions and early returns must leave the context ready for the next attempt.
                if (HasActiveTransaction)
                    await Rollback(CancellationToken.None);
            }
        }, ct);
    }

    public async Task Commit(CancellationToken ct = default)
    {
        var transaction = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Begin a transaction before committing.");

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException error)
        {
            throw new ConflictException("The record changed. Reload and try again.", error);
        }

        await transaction.CommitAsync(ct);
        await transaction.DisposeAsync();
        if (callbacks is not null)
            await callbacks.Run();
    }

    public async Task Rollback(CancellationToken ct = default)
    {
        try
        {
            await using var transaction = db.Database.CurrentTransaction;
            if (transaction is not null)
            {
                await transaction.RollbackAsync(ct);
                if (callbacks is not null)
                    await callbacks.RunRollback();
            }
        }
        finally
        {
            callbacks?.Clear();
            db.ChangeTracker.Clear();
        }
    }
}
