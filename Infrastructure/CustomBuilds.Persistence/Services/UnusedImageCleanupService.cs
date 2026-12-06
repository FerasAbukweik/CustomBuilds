using CustomBuilds.Application.Contracts.Images;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CustomBuilds.Persistence.Services;

internal sealed class UnusedImageCleanupService(
    IServiceScopeFactory scopes,
    ILogger<UnusedImageCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var images = scope.ServiceProvider.GetRequiredService<IImageService>();
                await images.DeleteUnusedAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(error, "Unable to check for unused images.");
            }
        }
    }
}
