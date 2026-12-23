using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.DTOs.Complaints;

/// <summary>Request to assign a complaint to a department staff member.</summary>
public sealed record AssignComplaintRequest
{
    [Required]
    public required string StaffId { get; init; }
}
