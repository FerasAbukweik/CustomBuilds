namespace CustomBuilds.Application.Exceptions;

public sealed class ConflictException(
    string message,
    Exception? innerException = null,
    string? code = null)
    : Exception(message, innerException)
{
    public string? Code { get; } = code;
}
