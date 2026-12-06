namespace CustomBuilds.Application.Features.Accounts.DTOs;

public sealed record SessionAccountDto(Guid Id, string Email, string Username, string[] Roles);
