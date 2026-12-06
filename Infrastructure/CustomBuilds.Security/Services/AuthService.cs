using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Application.Exceptions;
using CustomBuilds.Application.Features.Accounts.DTOs;
using CustomBuilds.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CustomBuilds.Security.Services;

internal sealed class AuthService(
    UserManager<StoreUser> users,
    SignInManager<StoreUser> signIn,
    ITokensService tokens) : IAuthService
{
    public async Task<AccountDto> Register(
        string email,
        string phone,
        string username,
        string password,
        CancellationToken ct = default)
    {
        email = email.Trim();
        phone = NormalizePhone(phone);
        await EnsureContactIsAvailable(email, phone, ct);

        var user = new StoreUser { Email = email, PhoneNumber = phone, UserName = username.Trim() };
        IdentityResult result;

        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConflictException("An account already uses these details.", error);
        }

        if (!result.Succeeded)
            throw new BusinessRuleException(string.Join(" ", result.Errors.Select(error => error.Description)));

        var role = await users.AddToRoleAsync(user, StoreRoles.User);
        if (!role.Succeeded)
            throw new InvalidOperationException("Could not assign the default account role.");

        return await IssueSession(user);
    }

    public async Task<AccountDto?> Login(
        string identifier,
        string password,
        CancellationToken ct = default)
    {
        identifier = identifier.Trim();
        var user = identifier.Contains('@')
            ? await users.FindByEmailAsync(identifier)
            : await FindByPhone(identifier, ct);

        if (user is null)
        {
            return null;
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return null;
        }

        return await IssueSession(user);
    }

    private async Task<AccountDto> IssueSession(StoreUser user)
    {
        var roles = await users.GetRolesAsync(user);
        return tokens.Issue(new SessionAccountDto(user.Id, user.Email!, user.UserName!, roles.ToArray()));
    }

    public Task<AccountDto?> Refresh(CancellationToken ct = default)
    {
        return tokens.Refresh(ct);
    }

    public Task Logout(CancellationToken ct = default)
    {
        return tokens.Clear(ct);
    }

    private async Task EnsureContactIsAvailable(
        string email,
        string phone,
        CancellationToken ct = default)
    {
        var normalizedEmail = users.NormalizeEmail(email);
        var matches = await users.Users
            .Where(user => user.PhoneNumber == phone || user.NormalizedEmail == normalizedEmail)
            .Select(user => new
            {
                Email = user.NormalizedEmail == normalizedEmail,
                Phone = user.PhoneNumber == phone
            })
            .ToArrayAsync(ct);

        var emailTaken = matches.Any(match => match.Email);
        var phoneTaken = matches.Any(match => match.Phone);
        if (emailTaken && phoneTaken)
            throw new ConflictException("This email and phone number are already registered.");
        if (emailTaken)
            throw new ConflictException("This email is already registered.", code: "emailTaken");
        if (phoneTaken)
            throw new ConflictException("This phone number is already registered.", code: "phoneTaken");
    }

    private async Task<StoreUser?> FindByPhone(
        string identifier,
        CancellationToken ct = default)
    {
        var phone = NormalizePhone(identifier, validateLength: false);
        return await users.Users.SingleOrDefaultAsync(user => user.PhoneNumber == phone, ct);
    }

    private static string NormalizePhone(
        string value,
        bool validateLength = true)
    {
        var phone = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (validateLength && phone.Length is < 7 or > 15)
            throw new BusinessRuleException("Enter a valid phone number.");

        return phone;
    }
}
