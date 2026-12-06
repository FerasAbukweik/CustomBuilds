namespace CustomBuilds.Application.Contracts.Identity;

public interface IAccessTokenService
{
    string Issue(
        Guid userId,
        string username,
        IEnumerable<string> roles);
}
