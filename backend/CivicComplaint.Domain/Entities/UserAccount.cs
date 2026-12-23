using CivicComplaint.Domain.Constants;

namespace CivicComplaint.Domain.Entities;

public class UserAccount
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.Citizen;
    public string? DepartmentId { get; set; }
}
