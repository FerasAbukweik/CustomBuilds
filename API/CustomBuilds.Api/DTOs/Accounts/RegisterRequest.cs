using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Accounts;

public sealed record RegisterRequest(
    [EmailAddress, Required, MaxLength(256)] string Email,
    [Required, MaxLength(32)] string Phone,
    [Required, MaxLength(50)] string Username,
    [Required, MinLength(8), MaxLength(128)] string Password);
