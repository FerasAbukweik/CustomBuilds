namespace CustomBuilds.Application.Contracts.Identity;

public interface ICookieService
{
    string? Read(string name);

    void Write(
        string name,
        string value,
        string path,
        TimeSpan maxAge);

    void Delete(
        string name,
        string path);
}
