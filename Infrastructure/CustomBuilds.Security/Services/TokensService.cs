using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Security.Options;
using CustomBuilds.Application.Utilities.Transactions;
using CustomBuilds.Application.Features.Accounts.DTOs;
using Microsoft.Extensions.Options;

namespace CustomBuilds.Security.Services;

internal sealed class TokensService(
    IAccessTokenService accessTokens,
    IRefreshTokenService refreshTokens,
    ICookieService cookies,
    StoreCommitCallbacks callbacks,
    IOptions<TokenSettings> options) : ITokensService
{
    private const string AccessCookiePath = "/";
    private const string RefreshCookiePath = "/api/auth";

    private TokenSettings Settings => options.Value;

    public AccountDto Issue(SessionAccountDto account)
    {
        var accessToken = accessTokens.Issue(account.Id, account.Username, account.Roles);
        var refreshToken = refreshTokens.Issue(account.Id);
        callbacks.Add(() =>
        {
            WriteCookies(accessToken, refreshToken);
            return Task.CompletedTask;
        }, required: true);

        return new(account.Id, account.Email);
    }

    public async Task<AccountDto?> Refresh(CancellationToken ct = default)
    {
        var account = await refreshTokens.Consume(cookies.Read(Settings.RefreshCookie), ct);
        return account is null ? null : Issue(account);
    }

    public async Task Clear(CancellationToken ct = default)
    {
        await refreshTokens.Revoke(cookies.Read(Settings.RefreshCookie), ct);

        callbacks.Add(() =>
        {
            cookies.Delete(Settings.AccessCookie, AccessCookiePath);
            cookies.Delete(Settings.RefreshCookie, RefreshCookiePath);
            return Task.CompletedTask;
        }, required: true);
    }

    private void WriteCookies(
        string accessToken,
        string refreshToken)
    {
        cookies.Write(
            Settings.AccessCookie,
            accessToken,
            AccessCookiePath,
            TimeSpan.FromMinutes(Settings.AccessTokenMinutes));

        cookies.Write(
            Settings.RefreshCookie,
            refreshToken,
            RefreshCookiePath,
            TimeSpan.FromDays(Settings.RefreshTokenDays));
    }
}
