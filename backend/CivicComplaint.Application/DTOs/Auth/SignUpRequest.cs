using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Credentials and profile details for creating an account.</summary>
public sealed record SignUpRequest
{
    [Required, MaxLength(120)]
    public required string FullName { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }
}
