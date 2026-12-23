namespace CivicComplaint.Application.DTOs.Auth;

public enum StaffMutationOutcome
{
    Updated,
    Deleted,
    NotFound,
    InvalidDepartment
}

public sealed record StaffMutationResult(
    StaffMutationOutcome Outcome,
    ManagedUserDto? User = null,
    long AssignmentsCleared = 0);
