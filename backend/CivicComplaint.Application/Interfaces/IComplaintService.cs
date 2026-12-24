
using CivicComplaint.Application.DTOs.Common;
using CivicComplaint.Application.DTOs.Complaints;

namespace CivicComplaint.Application.Interfaces;

public interface IComplaintService
{
    Task<IReadOnlyList<ComplaintDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<ComplaintDto?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<ComplaintResourceResult> GetByIdForUserAsync(
        string id,
        string role,
        string userId,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ComplaintDto>> GetMyComplaintsAsync(
        string citizenId,
        CancellationToken cancellationToken = default);

    Task<ComplaintResourceResult> GetByTicketNumberForUserAsync(
        string ticketNumber,
        string role,
        string userId,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<ComplaintDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default);

    Task<PaginatedResult<ComplaintDto>> GetPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? priority,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<ComplaintDto> CreateAsync(CreateComplaintRequest request, CancellationToken cancellationToken = default);


Task<ComplaintDto?> UpdateAsync(
    string id,
    UpdateComplaintRequest request,
    CancellationToken cancellationToken = default);

    Task<ComplaintOperationResult> UpdateStatusAsync(
        string id,
        UpdateComplaintStatusRequest request,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<ComplaintOperationResult> AssignStaffAsync(
        string id,
        string staffId,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<ComplaintOperationResult> UpdateClassificationAsync(
        string id,
        UpdateComplaintClassificationRequest request,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default);

    Task<ComplaintDto?> PatchAsync(
        string id,
        PatchComplaintRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default);
    
    Task<ComplaintOperationResult> SubmitClassificationForReviewAsync(
    string id, UpdateComplaintClassificationRequest request,
    string role, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ComplaintDto>> GetOverdueAsync(CancellationToken cancellationToken = default);
}
