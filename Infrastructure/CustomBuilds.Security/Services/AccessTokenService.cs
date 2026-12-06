using CustomBuilds.Application.Contracts.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CustomBuilds.Security.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CustomBuilds.Security.Services;

internal sealed class AccessTokenService(IOptions<TokenSettings> options) : IAccessTokenService
{
    public string Issue(
        Guid userId,
        string username,
        IEnumerable<string> roles)
    {
        var settings = options.Value;

        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, userId.ToString("D")),
            new(ClaimTypes.Name, username),
            .. roles.Select(role => new Claim(ClaimTypes.Role, role))
        ];

        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            expires: DateTime.UtcNow.AddMinutes(settings.AccessTokenMinutes),
            signingCredentials: new SigningCredentials(settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
