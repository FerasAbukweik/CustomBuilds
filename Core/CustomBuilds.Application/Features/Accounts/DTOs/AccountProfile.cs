namespace CustomBuilds.Application.Features.Accounts.DTOs;

public sealed record AccountProfile(
    Guid Id,
    string Username,
    string Email,
    string Phone,
    DateTimeOffset Joined);
