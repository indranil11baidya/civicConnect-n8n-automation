using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Application.Interfaces;

public interface IDepartmentRepository
{
    Task<Department?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Department>> GetAllActiveAsync(
        CancellationToken cancellationToken = default);
}