namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Department staff identity available for complaint assignment.</summary>
public sealed record StaffMemberDto(
    string Id,
    string FullName,
    string Email,
    string? DepartmentId);
