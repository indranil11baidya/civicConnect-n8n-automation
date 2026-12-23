namespace CivicComplaint.Application.DTOs.Auth;

/// <summary>JWT and basic account details returned after authentication.</summary>
public sealed record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string UserId,
    string FullName,
    string Email,
    string Role,
    string? DepartmentId);
