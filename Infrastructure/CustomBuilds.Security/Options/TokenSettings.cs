using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CustomBuilds.Security.Options;

public sealed class TokenSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string AccessCookie { get; set; } = "";
    public string RefreshCookie { get; set; } = "";
    public string Key { get; set; } = "";
    public int AccessTokenMinutes { get; set; }
    public int RefreshTokenDays { get; set; }
    public int ClockSkewSeconds { get; set; }

    internal SymmetricSecurityKey CreateSigningKey()
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
    }
}
