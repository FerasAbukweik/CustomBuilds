using CustomBuilds.Application.Contracts.Identity;

namespace CustomBuilds.Api.Services;

internal sealed class CookieService(IHttpContextAccessor http) : ICookieService
{
    private HttpContext Context => http.HttpContext
        ?? throw new InvalidOperationException("An HTTP request is required.");

    public string? Read(string name)
    {
        return Context.Request.Cookies[name];
    }

    public void Write(
        string name,
        string value,
        string path,
        TimeSpan maxAge)
    {
        var context = Context;
        var options = CreateOptions(context, path);
        options.MaxAge = maxAge;

        context.Response.Cookies.Append(name, value, options);
    }

    public void Delete(
        string name,
        string path)
    {
        var context = Context;

        context.Response.Cookies.Delete(name, CreateOptions(context, path));
    }

    private static CookieOptions CreateOptions(
        HttpContext context,
        string path)
    {
        return new()
        {
            Path = path,
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Strict
        };
    }
}
