using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Updates a department staff member's name and department.</summary>
public sealed record UpdateManagedStaffRequest
{
    [Required, MaxLength(120)]
    public required string FullName { get; init; }

    [Required]
    public required string DepartmentId { get; init; }
}
