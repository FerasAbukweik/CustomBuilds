namespace CustomBuilds.Application.Utilities;

public interface IRequestHandler<TRequest> where TRequest : class
{
    Task Handle(
        TRequest request,
        CancellationToken cancellationToken = default);
}

public interface IRequestHandler<TRequest, TResponse> where TRequest : class
{
    Task<TResponse> Handle(
        TRequest request,
        CancellationToken cancellationToken = default);
}
