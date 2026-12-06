using System.ComponentModel.DataAnnotations;

namespace CustomBuilds.Api.DTOs.Accounts;

public sealed record LoginRequest(
    [Required, MaxLength(256)] string Identifier,
    [Required, MaxLength(128)] string Password);
