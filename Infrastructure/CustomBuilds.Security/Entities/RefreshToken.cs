namespace CustomBuilds.Security;

public sealed class RefreshToken
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Hash { get; init; }
    public required Guid UserId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public Guid Version { get; private set; } = Guid.NewGuid();
}
