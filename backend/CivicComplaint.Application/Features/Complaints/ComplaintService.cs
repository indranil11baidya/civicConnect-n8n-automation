
using CivicComplaint.Application.DTOs.Common;
using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Entities;
using FluentValidation;
using CivicComplaint.Application.Features.Departments.Services;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.ValueObjects;
using CivicComplaint.Application.Options;
using Microsoft.Extensions.Options;

namespace CivicComplaint.Application.Features.Complaints.Services;

public class ComplaintService : IComplaintService
{
    private readonly IComplaintRepository _complaintRepository;
    private readonly IAuthRepository _authRepository;
    private readonly IValidator<CreateComplaintRequest> _createComplaintValidator;
    private readonly SlaCalculationService _slaCalculationService;
    private readonly DepartmentAssignmentService _departmentAssignmentService;

    private readonly IValidator<UpdateComplaintRequest>
        _updateComplaintValidator;

    private readonly IValidator<UpdateComplaintStatusRequest>
        _updateComplaintStatusValidator;

    private readonly IValidator<UpdateComplaintClassificationRequest>
        _updateComplaintClassificationValidator;

    private readonly IOptions<AiClassificationOptions> _aiClassificationOptions;

    public ComplaintService(
        IComplaintRepository complaintRepository,
        IAuthRepository authRepository,
        IValidator<CreateComplaintRequest> createComplaintValidator,
        DepartmentAssignmentService departmentAssignmentService,
        SlaCalculationService slaCalculationService,
        IValidator<UpdateComplaintRequest> updateComplaintValidator,
        IValidator<UpdateComplaintStatusRequest> updateComplaintStatusValidator,
        IValidator<UpdateComplaintClassificationRequest>
            updateComplaintClassificationValidator,
        IOptions<AiClassificationOptions> aiClassificationOptions)
    {
        _complaintRepository = complaintRepository;
        _authRepository = authRepository;
        _createComplaintValidator = createComplaintValidator;
        _departmentAssignmentService = departmentAssignmentService;
        _slaCalculationService = slaCalculationService;
        _updateComplaintValidator = updateComplaintValidator;
        _updateComplaintStatusValidator = updateComplaintStatusValidator;
        _updateComplaintClassificationValidator =
            updateComplaintClassificationValidator;
        _aiClassificationOptions = aiClassificationOptions;
    }

    public async Task<IReadOnlyList<ComplaintDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var complaints = await _complaintRepository.GetAllAsync(
            cancellationToken);

        return complaints.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<ComplaintDto>> GetOverdueAsync(
    CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        var complaints = await _complaintRepository.GetOverdueAsync(
            utcNow,
            cancellationToken);

        return complaints
            .Select(MapToDto)
            .ToList();
    }

    public async Task<ComplaintDto?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        return complaint is null ? null : MapToDto(complaint);
    }

    public async Task<ComplaintResourceResult> GetByIdForUserAsync(
        string id,
        string role,
        string userId,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        return BuildReadableResult(
            complaint, role, userId, departmentId);
    }

    public async Task<IReadOnlyList<ComplaintDto>> GetMyComplaintsAsync(
        string citizenId,
        CancellationToken cancellationToken = default)
    {
        var complaints = await _complaintRepository.GetByCitizenIdAsync(
            citizenId,
            cancellationToken);

        return complaints.Select(MapToDto).ToList();
    }

    public async Task<ComplaintResourceResult> GetByTicketNumberForUserAsync(
        string ticketNumber,
        string role,
        string userId,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _complaintRepository.GetByTicketNumberAsync(
            ticketNumber,
            cancellationToken);

        return BuildReadableResult(
            complaint, role, userId, departmentId);
    }

    public async Task<ComplaintDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var counts = await _complaintRepository.GetStatusCountsAsync(
            cancellationToken);

        return new ComplaintDashboardDto(
            counts.Total,
            counts.Submitted,
            counts.InProgress,
            counts.Resolved);
    }

    public async Task<PaginatedResult<ComplaintDto>> GetPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? priority,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var result = await _complaintRepository.GetPagedAsync(
            page,
            pageSize,
            status,
            priority,
            departmentId,
            cancellationToken);

        return new PaginatedResult<ComplaintDto>
        {
            Items = result.Items.Select(MapToDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = result.TotalCount
        };
    }

    private static ComplaintDto MapToDto(Complaint complaint)
    {
        return new ComplaintDto
        {
            Id = complaint.Id,
            TicketNumber = complaint.TicketNumber,
            Title = complaint.Title,
            Description = complaint.Description,
            Category = complaint.Category,
            Priority = complaint.Priority,
            Status = complaint.Status,

            Location = new ComplaintLocationDto
            {
                Address = complaint.Location.Address,
                City = complaint.Location.City,
                State = complaint.Location.State,
                PostalCode = complaint.Location.PostalCode,
                Latitude = complaint.Location.Latitude,
                Longitude = complaint.Location.Longitude
            },

            DepartmentId = complaint.DepartmentId,
            AssignedStaffId = complaint.AssignedStaffId,
            CreatedAt = complaint.CreatedAt,
            UpdatedAt = complaint.UpdatedAt,
            SlaDueAt = complaint.SlaDueAt
        };
    }

    public async Task<ComplaintDto> CreateAsync(
        CreateComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createComplaintValidator.ValidateAndThrowAsync(
            request,
            cancellationToken);

        var now = DateTime.UtcNow;

        var departmentId =
            await _departmentAssignmentService.GetDepartmentIdAsync(
                request.Category,
                cancellationToken);

        var slaDueAt = _slaCalculationService.CalculateDueDate(
            request.Priority,
            now);

        var complaint = new Complaint
        {
            Id = $"complaint_{Guid.NewGuid():N}",
            TicketNumber =
                $"CCM-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            CitizenId = request.CitizenId,
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Priority = request.Priority,
            Status = "Submitted",
            DepartmentId = departmentId,

            Location = new ComplaintLocation
            {
                Address = request.Location.Address,
                City = request.Location.City,
                State = request.Location.State,
                PostalCode = request.Location.PostalCode,
                Latitude = request.Location.Latitude,
                Longitude = request.Location.Longitude
            },

            CreatedAt = now,
            UpdatedAt = now,
            SlaDueAt = slaDueAt
        };

        await _complaintRepository.CreateAsync(
            complaint,
            cancellationToken);

        return MapToDto(complaint);
    }

    public async Task<ComplaintDto?> UpdateAsync(
        string id,
        UpdateComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        await _updateComplaintValidator.ValidateAndThrowAsync(
            request,
            cancellationToken);

        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
            return null;

        return await ApplyUpdateAsync(
            complaint, request, cancellationToken);
    }

    public async Task<ComplaintDto?> PatchAsync(
        string id,
        PatchComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
            return null;

        var updateRequest = new UpdateComplaintRequest
        {
            Title = request.Title ?? complaint.Title,
            Description = request.Description ?? complaint.Description,
            Category = request.Category ?? complaint.Category,
            Priority = request.Priority ?? complaint.Priority,

            Location = new ComplaintLocationDto
            {
                Address = request.Location?.Address ?? complaint.Location.Address,
                City = request.Location?.City ?? complaint.Location.City,
                State = request.Location?.State ?? complaint.Location.State,
                PostalCode = request.Location?.PostalCode ?? complaint.Location.PostalCode,
                Latitude = request.Location?.Latitude ?? complaint.Location.Latitude,
                Longitude = request.Location?.Longitude ?? complaint.Location.Longitude
            }
        };

        await _updateComplaintValidator.ValidateAndThrowAsync(
            updateRequest,
            cancellationToken);

        return await ApplyUpdateAsync(
            complaint, updateRequest, cancellationToken);
    }

    public async Task<ComplaintOperationResult> UpdateStatusAsync(
        string id,
        UpdateComplaintStatusRequest request,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        await _updateComplaintStatusValidator.ValidateAndThrowAsync(
            request,
            cancellationToken);

        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
        }

        if (!CanManageComplaint(complaint, role, departmentId))
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.Forbidden);
        }

        complaint.Status = ComplaintStatuses.All.Single(
            status => string.Equals(
                status,
                request.Status,
                StringComparison.OrdinalIgnoreCase));

        complaint.UpdatedAt = DateTime.UtcNow;

        var updated = await _complaintRepository.UpdateAsync(
            complaint,
            cancellationToken);

        return updated
            ? new ComplaintOperationResult(
                ComplaintOperationOutcome.Succeeded,
                MapToDto(complaint))
            : new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
    }

    public async Task<ComplaintOperationResult> AssignStaffAsync(
        string id,
        string staffId,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
        }

        if (!CanManageComplaint(complaint, role, departmentId))
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.Forbidden);
        }

        var staff = await _authRepository.GetByIdAsync(
            staffId,
            cancellationToken);

        if (staff is null ||
            !string.Equals(
                staff.Role,
                UserRoles.DepartmentStaff,
                StringComparison.Ordinal) ||
            !string.Equals(
                staff.DepartmentId,
                complaint.DepartmentId,
                StringComparison.Ordinal))
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.InvalidAssignee);
        }

        complaint.AssignedStaffId = staff.Id;
        complaint.UpdatedAt = DateTime.UtcNow;

        var updated = await _complaintRepository.UpdateAsync(
            complaint,
            cancellationToken);

        return updated
            ? new ComplaintOperationResult(
                ComplaintOperationOutcome.Succeeded,
                MapToDto(complaint))
            : new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
    }

    public async Task<ComplaintOperationResult> UpdateClassificationAsync(
        string id,
        UpdateComplaintClassificationRequest request,
        string role,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        await _updateComplaintClassificationValidator.ValidateAndThrowAsync(
            request,
            cancellationToken);

        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
        }

        var isAutomationService = string.Equals(
    role,
    UserRoles.AutomationService,
    StringComparison.Ordinal);

        if (!isAutomationService &&
            !CanManageComplaint(complaint, role, departmentId))
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.Forbidden);
        }

        var categoryChanged = request.Category is not null &&
            !string.Equals(
                complaint.Category,
                request.Category,
                StringComparison.OrdinalIgnoreCase);

        var priorityChanged = request.Priority is not null &&
            !string.Equals(
                complaint.Priority,
                request.Priority,
                StringComparison.OrdinalIgnoreCase);

        if (categoryChanged)
        {
            var newDepartmentId =
                await _departmentAssignmentService.GetDepartmentIdAsync(
                    request.Category!,
                    cancellationToken);

            if (complaint.DepartmentId != newDepartmentId)
            {
                complaint.DepartmentId = newDepartmentId;
                complaint.AssignedStaffId = null;
            }

            complaint.Category = request.Category!;
        }

        if (priorityChanged)
        {
            complaint.Priority = request.Priority!;

            complaint.SlaDueAt = _slaCalculationService.CalculateDueDate(
                complaint.Priority,
                DateTime.UtcNow);
        }

        // Save AI classification metadata when provided.
        if (request.Confidence.HasValue ||
            !string.IsNullOrWhiteSpace(request.Provider) ||
            !string.IsNullOrWhiteSpace(request.SuggestedDepartmentCode))
        {
            complaint.AiClassification = new AiClassification
            {
                Provider = request.Provider ?? "Unknown",

                Confidence = request.Confidence ?? 0,

                SuggestedCategory =
                    request.Category ?? complaint.Category,

                SuggestedPriority =
                    request.Priority ?? complaint.Priority,

                SuggestedDepartmentCode =
                    request.SuggestedDepartmentCode,

                // Temporary default.
                // Replace with a server-side review policy.
                RequiresReview = (request.Confidence ?? 0)
   < _aiClassificationOptions.Value.ConfidenceThreshold
            };
        }

        complaint.UpdatedAt = DateTime.UtcNow;

        var updated = await _complaintRepository.UpdateAsync(
            complaint,
            cancellationToken);

        return updated
            ? new ComplaintOperationResult(
                ComplaintOperationOutcome.Succeeded,
                MapToDto(complaint))
            : new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
    }

    public Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return _complaintRepository.DeleteAsync(
            id, cancellationToken);
    }

    private async Task<ComplaintDto?> ApplyUpdateAsync(
        Complaint complaint,
        UpdateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var categoryChanged = !string.Equals(
            complaint.Category,
            request.Category,
            StringComparison.OrdinalIgnoreCase);

        var priorityChanged = !string.Equals(
            complaint.Priority,
            request.Priority,
            StringComparison.OrdinalIgnoreCase);

        if (categoryChanged)
        {
            var newDepartmentId =
                await _departmentAssignmentService.GetDepartmentIdAsync(
                    request.Category,
                    cancellationToken);

            if (complaint.DepartmentId != newDepartmentId)
            {
                complaint.DepartmentId = newDepartmentId;
                complaint.AssignedStaffId = null;
            }
        }

        complaint.Title = request.Title;
        complaint.Description = request.Description;
        complaint.Category = request.Category;
        complaint.Priority = request.Priority;

        complaint.Location = new ComplaintLocation
        {
            Address = request.Location.Address,
            City = request.Location.City,
            State = request.Location.State,
            PostalCode = request.Location.PostalCode,
            Latitude = request.Location.Latitude,
            Longitude = request.Location.Longitude
        };

        var now = DateTime.UtcNow;

        if (priorityChanged)
        {
            complaint.SlaDueAt =
                _slaCalculationService.CalculateDueDate(
                    request.Priority,
                    now);
        }

        complaint.UpdatedAt = now;

        var updated = await _complaintRepository.UpdateAsync(
            complaint,
            cancellationToken);

        if (!updated)
            return null;

        return MapToDto(complaint);
    }

    private static ComplaintResourceResult BuildReadableResult(
        Complaint? complaint,
        string role,
        string userId,
        string? departmentId)
    {
        if (complaint is null)
        {
            return new ComplaintResourceResult(
                ComplaintResourceOutcome.NotFound);
        }

        var allowed =
            string.Equals(
                role,
                UserRoles.Admin,
                StringComparison.Ordinal) ||

            (string.Equals(
                role,
                UserRoles.Citizen,
                StringComparison.Ordinal) &&
             string.Equals(
                complaint.CitizenId,
                userId,
                StringComparison.Ordinal)) ||

            (string.Equals(
                role,
                UserRoles.DepartmentStaff,
                StringComparison.Ordinal) &&
             !string.IsNullOrWhiteSpace(departmentId) &&
             string.Equals(
                complaint.DepartmentId,
                departmentId,
                StringComparison.Ordinal));

        return allowed
            ? new ComplaintResourceResult(
                ComplaintResourceOutcome.Found,
                MapToDto(complaint))
            : new ComplaintResourceResult(
                ComplaintResourceOutcome.Forbidden);
    }
    public async Task<ComplaintOperationResult> SubmitClassificationForReviewAsync(
        string id,
        UpdateComplaintClassificationRequest request,
        string role,
        CancellationToken cancellationToken = default)
    {
        await _updateComplaintClassificationValidator.ValidateAndThrowAsync(
            request,
            cancellationToken);

        if (!string.Equals(
            role,
            UserRoles.AutomationService,
            StringComparison.Ordinal))
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.Forbidden);
        }

        var complaint = await _complaintRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (complaint is null)
        {
            return new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
        }

        complaint.AiClassification = new AiClassification
        {
            Provider = request.Provider ?? "Unknown",
            Confidence = request.Confidence ?? 0,
            SuggestedCategory = request.Category ?? complaint.Category,
            SuggestedPriority = request.Priority ?? complaint.Priority,
            SuggestedDepartmentCode = request.SuggestedDepartmentCode,
            RequiresReview = true
        };

        complaint.UpdatedAt = DateTime.UtcNow;

        var updated = await _complaintRepository.UpdateAsync(
            complaint,
            cancellationToken);

        return updated
            ? new ComplaintOperationResult(
                ComplaintOperationOutcome.Succeeded,
                MapToDto(complaint))
            : new ComplaintOperationResult(
                ComplaintOperationOutcome.NotFound);
    }
    private static bool CanManageComplaint(
        Complaint complaint,
        string role,
        string? departmentId) =>
        string.Equals(
            role,
            UserRoles.Admin,
            StringComparison.Ordinal) ||

        (string.Equals(
            role,
            UserRoles.DepartmentStaff,
            StringComparison.Ordinal) &&
         !string.IsNullOrWhiteSpace(departmentId) &&
         string.Equals(
            complaint.DepartmentId,
            departmentId,
            StringComparison.Ordinal));
}
