using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Application.Interfaces;

public interface IAuthRepository
{
    Task<UserAccount?> GetByIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<UserAccount?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserAccount>> GetDepartmentStaffAsync(
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserAccount>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default);

    Task<bool> HasAnyAdminAsync(
        CancellationToken cancellationToken = default);

    Task<bool> CreateFirstAdminAsync(
        UserAccount user,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateStaffAsync(
        UserAccount user,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteStaffAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> CreateAsync(
        UserAccount user,
        CancellationToken cancellationToken = default);
}
