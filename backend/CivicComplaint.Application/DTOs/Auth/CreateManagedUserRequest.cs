using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Request to create an administrator, department staff, or automation service account.</summary>
public sealed record CreateManagedUserRequest
{
    [Required, MaxLength(120)]
    public required string FullName { get; init; }

    [Required, EmailAddress, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(128)]
    public required string Password { get; init; }

    [Required, RegularExpression("^(Admin|DepartmentStaff|AutomationService)$")]
    public required string Role { get; init; }

    public string? DepartmentId { get; init; }
}
