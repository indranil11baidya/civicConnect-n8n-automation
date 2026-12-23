namespace CivicComplaint.Application.DTOs.Auth;

public enum UserProvisioningOutcome
{
    Created,
    EmailAlreadyExists,
    InvalidRole,
    InvalidDepartment
}

public sealed record UserProvisioningResult(
    UserProvisioningOutcome Outcome,
    ManagedUserDto? User = null);

public enum AdminBootstrapOutcome
{
    Created,
    NotConfigured,
    InvalidToken,
    AlreadyInitialized,
    EmailAlreadyExists
}

public sealed record AdminBootstrapResult(
    AdminBootstrapOutcome Outcome,
    AuthResponse? Session = null);
