namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>Safe account details shown to administrators.</summary>
public sealed record ManagedUserDto(
    string Id,
    string FullName,
    string Email,
    string Role,
    string? DepartmentId,
    string? DepartmentName);
