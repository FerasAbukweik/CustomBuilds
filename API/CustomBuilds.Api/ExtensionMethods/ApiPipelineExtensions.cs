using CustomBuilds.Api.Hubs;
using CustomBuilds.Api.Middlewares;

namespace CustomBuilds.Api.ExtensionMethods;

public static class ApiPipelineExtensions
{
    public static void UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseRouting();
        app.UseCors();
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api") &&
                !HttpMethods.IsGet(context.Request.Method) &&
                !HttpMethods.IsHead(context.Request.Method) &&
                !context.Request.Headers.ContainsKey("X-CustomBuilds-Request"))
            {
                await Results.BadRequest(new { detail = "The request header is missing." }).ExecuteAsync(context);
                return;
            }

            await next(context);
        });
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHub<NotificationHub>("/hubs/notifications", options => options.CloseOnAuthenticationExpiration = true);
    }
}
