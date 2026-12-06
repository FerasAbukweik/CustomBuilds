using System.Diagnostics;
using Microsoft.Extensions.Logging;
using CustomBuilds.Application.Utilities;

namespace CustomBuilds.Application.Decorators
{
    public sealed class LoggingDecorator<TRequest, TResponse> : IRequestHandler<TRequest, TResponse>
        where TRequest : class
    {
        private readonly IRequestHandler<TRequest, TResponse> inner;
        private readonly ILogger<LoggingDecorator<TRequest, TResponse>> logger;

        public LoggingDecorator(
            IRequestHandler<TRequest, TResponse> inner,
            ILogger<LoggingDecorator<TRequest, TResponse>> logger)
        {
            this.inner = inner;
            this.logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            CancellationToken cancellationToken = default)
        {
            var handler = inner.GetType().Name;
            var requestName = typeof(TRequest).Name;
            var stopwatch = Stopwatch.StartNew();
            logger.LogInformation("{Handler} handling {RequestType}", handler, requestName);

            try
            {
                var result = await inner.Handle(request, cancellationToken);
                logger.LogInformation("{Handler} handled {RequestType} in {ElapsedMs}ms",
                    handler, requestName, stopwatch.ElapsedMilliseconds);

                return result;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug("{Handler} cancelled {RequestType} after {ElapsedMs}ms",
                    handler, requestName, stopwatch.ElapsedMilliseconds);
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError("{Handler} failed {RequestType} after {ElapsedMs}ms ({ExceptionType})",
                    handler, requestName, stopwatch.ElapsedMilliseconds, exception.GetType().Name);
                throw;
            }
        }
    }

    public sealed class LoggingDecorator<TRequest> : IRequestHandler<TRequest>
        where TRequest : class
    {
        private readonly IRequestHandler<TRequest> inner;
        private readonly ILogger<LoggingDecorator<TRequest>> logger;

        public LoggingDecorator(
            IRequestHandler<TRequest> inner,
            ILogger<LoggingDecorator<TRequest>> logger)
        {
            this.inner = inner;
            this.logger = logger;
        }

        public async Task Handle(
            TRequest request,
            CancellationToken cancellationToken = default)
        {
            var handler = inner.GetType().Name;
            var requestName = typeof(TRequest).Name;
            var stopwatch = Stopwatch.StartNew();
            logger.LogInformation("{Handler} handling {RequestType}", handler, requestName);

            try
            {
                await inner.Handle(request, cancellationToken);
                logger.LogInformation("{Handler} handled {RequestType} in {ElapsedMs}ms",
                    handler, requestName, stopwatch.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogDebug("{Handler} cancelled {RequestType} after {ElapsedMs}ms",
                    handler, requestName, stopwatch.ElapsedMilliseconds);
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError("{Handler} failed {RequestType} after {ElapsedMs}ms ({ExceptionType})",
                    handler, requestName, stopwatch.ElapsedMilliseconds, exception.GetType().Name);
                throw;
            }
        }
    }
}
