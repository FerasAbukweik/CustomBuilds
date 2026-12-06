using CustomBuilds.Application.Contracts.Identity;
using System.Security.Cryptography;
using System.Text;
using CustomBuilds.Security.Options;
using CustomBuilds.Application.Features.Accounts.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CustomBuilds.Security.Services;

internal sealed class RefreshTokenService(
    ApplicationSecurityDbContext db,
    IOptions<TokenSettings> options) : IRefreshTokenService
{
    public string Issue(Guid userId)
    {
        var value = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        db.RefreshTokens.Add(new RefreshToken
        {
            Hash = Hash(value),
            UserId = userId,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(options.Value.RefreshTokenDays)
        });

        return value;
    }

    public async Task<SessionAccountDto?> Consume(
        string? token,
        CancellationToken ct = default)
    {
        if (token is not { Length: 64 })
        {
            return null;
        }

        var hash = Hash(token);
        var old = await (
            from tokenRow in db.RefreshTokens
            from user in db.Users.Where(user => user.Id == tokenRow.UserId)
            where tokenRow.Hash == hash
            select new
            {
                tokenRow.Id,
                tokenRow.Version,
                tokenRow.ExpiresAt,
                user.LockoutEnabled,
                user.LockoutEnd,
                Account = new SessionAccountDto(user.Id, user.Email!, user.UserName!,
                    db.Roles.Where(role => db.UserRoles.Any(link => link.RoleId == role.Id && link.UserId == user.Id))
                        .Select(role => role.Name!).ToArray())
            }).SingleOrDefaultAsync(ct);

        var now = DateTimeOffset.UtcNow;
        if (old is null || old.ExpiresAt <= now || (old.LockoutEnabled && old.LockoutEnd >= now))
            return null;

        // Claim the current token before issuing its replacement in the same transaction.
        var claimed = await db.RefreshTokens.Where(item => item.Id == old.Id && item.Version == old.Version)
            .ExecuteDeleteAsync(ct);

        return claimed == 0 ? null : old.Account;
    }

    public async Task Revoke(
        string? token,
        CancellationToken ct = default)
    {
        if (token is not { Length: 64 })
        {
            return;
        }

        var hash = Hash(token);

        await db.RefreshTokens.Where(item => item.Hash == hash).ExecuteDeleteAsync(ct);
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
