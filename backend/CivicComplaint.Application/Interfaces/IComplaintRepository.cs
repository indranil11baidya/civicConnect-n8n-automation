
using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Application.Interfaces;

public interface IComplaintRepository
{
    Task<Complaint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<Complaint?> GetByTicketNumberAsync(
        string ticketNumber,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Complaint>> GetByCitizenIdAsync(
        string citizenId,
        CancellationToken cancellationToken = default);

    Task<(long Total, long Submitted, long InProgress, long Resolved)>
        GetStatusCountsAsync(CancellationToken cancellationToken = default);

    Task<long> UnassignStaffAsync(
        string staffId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Complaint>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Complaint> Items, long TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? priority,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task CreateAsync(Complaint complaint, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
    Complaint complaint,
    CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Complaint>> GetOverdueAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}
