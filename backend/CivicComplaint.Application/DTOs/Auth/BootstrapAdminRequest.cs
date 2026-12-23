using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Request to create the first administrator using a bootstrap secret.</summary>
public sealed record BootstrapAdminRequest
{
    [Required, MaxLength(120)]
    public required string FullName { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }

    [Required, MinLength(32)]
    public required string BootstrapToken { get; init; }
}
