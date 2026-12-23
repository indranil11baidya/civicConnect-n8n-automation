using CivicComplaint.Application.DTOs.Auth;

namespace CivicComplaint.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse?> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StaffMemberDto>> GetDepartmentStaffAsync(
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ManagedUserDto>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentOptionDto>> GetActiveDepartmentsAsync(
        CancellationToken cancellationToken = default);

    Task<UserProvisioningResult> CreateManagedUserAsync(
        CreateManagedUserRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminBootstrapResult> BootstrapFirstAdminAsync(
        BootstrapAdminRequest request,
        CancellationToken cancellationToken = default);

    Task<StaffMutationResult> UpdateDepartmentStaffAsync(
        string userId,
        UpdateManagedStaffRequest request,
        CancellationToken cancellationToken = default);

    Task<StaffMutationResult> DeleteDepartmentStaffAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
