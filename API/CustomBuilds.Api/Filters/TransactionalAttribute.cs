using CustomBuilds.Application.Contracts.Transactions;
using CustomBuilds.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CustomBuilds.Api.Filters;

[AttributeUsage(AttributeTargets.Method)]
public class TransactionalAttribute<TContext>(bool commitOnUnauthorized = false)
    : Attribute, IAsyncActionFilter where TContext : class
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var unitOfWork = services.GetRequiredService<IUnitOfWork<TContext>>();
        var actionStarted = false;

        await unitOfWork.Begin(async ct =>
        {
            // A retry may reopen a failed transaction, but MVC's action delegate is single-use.
            if (actionStarted)
                throw new InvalidOperationException("Cannot replay an HTTP action that has already started.");

            actionStarted = true;
            var executed = await next();
            if (!unitOfWork.HasActiveTransaction)
                return;

            if (ShouldCommit(executed))
                await unitOfWork.Commit(ct);
            else
                await unitOfWork.Rollback(CancellationToken.None);
        }, context.HttpContext.RequestAborted);
    }

    private bool ShouldCommit(ActionExecutedContext executed)
    {
        if (executed.Canceled || executed.Exception is not null)
            return false;

        var status = (executed.Result as IStatusCodeActionResult)?.StatusCode
            ?? ((executed.Result as ObjectResult)?.Value as ProblemDetails)?.Status
            ?? executed.HttpContext.Response.StatusCode;

        return status is >= 200 and < 300 || commitOnUnauthorized && status == StatusCodes.Status401Unauthorized;
    }

}

public sealed class TransactionalAttribute : TransactionalAttribute<ApplicationDbContext>
{
}
