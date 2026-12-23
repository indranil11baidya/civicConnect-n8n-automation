using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Domain.Constants;
using FluentValidation;

namespace CivicComplaint.Application.Features.Complaints.Validators;

public sealed class UpdateComplaintStatusValidator
    : AbstractValidator<UpdateComplaintStatusRequest>
{
    public UpdateComplaintStatusValidator()
    {
        RuleFor(request => request.Status)
            .Must(status => ComplaintStatuses.All.Contains(
                status,
                StringComparer.OrdinalIgnoreCase))
            .WithMessage(
                $"Status must be one of: {string.Join(", ", ComplaintStatuses.All)}.");
    }
}
