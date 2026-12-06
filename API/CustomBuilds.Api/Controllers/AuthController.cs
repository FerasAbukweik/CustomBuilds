using CustomBuilds.Api.DTOs.Accounts;
using CustomBuilds.Api.ExtensionMethods;
using CustomBuilds.Api.Filters;
using CustomBuilds.Application.Features.Accounts.Commands.Login;
using CustomBuilds.Application.Features.Accounts.Commands.Logout;
using CustomBuilds.Application.Features.Accounts.Commands.RefreshSession;
using CustomBuilds.Application.Features.Accounts.Commands.RegisterAccount;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Application.Features.Accounts.Queries.GetAccount;
using CustomBuilds.Application.Utilities;
using CustomBuilds.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CustomBuilds.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/auth")]
public sealed class AuthController(IMediator mediator) : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountDto>> Me(CancellationToken ct = default)
    {
        if (User.GetUserId() is not { } id)
        {
            return Unauthorized();
        }

        var account = await mediator.Send(new GetAccountQuery(id), ct);
        return account is null ? Unauthorized() : account;
    }

    [HttpGet("is-admin")]
    [Authorize(Roles = nameof(StoreRoleName.Admin))]
    public IActionResult IsAdmin()
    {
        return Ok();
    }

    [HttpPost("register"), EnableRateLimiting("account")]
    [Transactional<ApplicationSecurityDbContext>]
    public async Task<ActionResult<AccountDto>> Register(
        RegisterRequest input,
        CancellationToken ct = default)
    {
        return await mediator.Send(new RegisterAccountCommand(input.Email, input.Phone,
            input.Username, input.Password), ct);
    }

    [HttpPost("login"), EnableRateLimiting("account")]
    [Transactional<ApplicationSecurityDbContext>(commitOnUnauthorized: true)]
    public async Task<ActionResult<AccountDto>> Login(
        LoginRequest input,
        CancellationToken ct = default)
    {
        var account = await mediator.Send(new LoginCommand(input.Identifier, input.Password), ct);
        return account is null
            ? Unauthorized(new { code = "credentials", detail = "Email, phone number, or password is incorrect." })
            : account;
    }

    [HttpPost("refresh-token")]
    [Transactional<ApplicationSecurityDbContext>]
    public async Task<ActionResult<AccountDto>> Refresh(CancellationToken ct = default)
    {
        var account = await mediator.Send(new RefreshSessionCommand(), ct);
        return account is null ? Unauthorized() : account;
    }

    [HttpPost("logout")]
    [Transactional<ApplicationSecurityDbContext>]
    public async Task<IActionResult> Logout(CancellationToken ct = default)
    {
        await mediator.Send(new LogoutCommand(), ct);
        return NoContent();
    }
}
