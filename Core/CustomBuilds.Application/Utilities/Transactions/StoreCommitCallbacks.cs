using Microsoft.Extensions.Logging;

namespace CustomBuilds.Application.Utilities.Transactions;

public sealed class StoreCommitCallbacks(ILogger<StoreCommitCallbacks> logger)
{
    private readonly Queue<(Func<Task> Action, bool Required)> pending = new();
    private readonly Queue<Func<Task>> rollback = new();

    public void Add(
        Func<Task> action,
        bool required = false)
    {
        pending.Enqueue((action, required));
    }

    public void OnRollback(Func<Task> action)
    {
        rollback.Enqueue(action);
    }

    public async Task RunRollback()
    {
        while (rollback.TryDequeue(out var action))
        {
            try
            {
                await action();
            }
            catch (Exception error)
            {
                logger.LogError(error, "A callback failed after the store transaction rolled back.");
            }
        }
    }

    public void Clear()
    {
        pending.Clear();
        rollback.Clear();
    }

    public async Task Run()
    {
        rollback.Clear();
        while (pending.TryDequeue(out var callback))
        {
            try
            {
                await callback.Action();
            }
            catch (Exception error) when (!callback.Required)
            {
                logger.LogError(error, "A callback failed after the store transaction committed.");
            }
        }
    }
}
