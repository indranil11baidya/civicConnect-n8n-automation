using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Credentials for signing in to an account.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}
