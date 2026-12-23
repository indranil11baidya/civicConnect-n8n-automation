using CivicComplaint.Application.DTOs.Complaints;
using FluentValidation;

namespace CivicComplaint.Application.Features.Complaints.Validators;

public sealed class UpdateComplaintClassificationValidator
    : AbstractValidator<UpdateComplaintClassificationRequest>
{
    public UpdateComplaintClassificationValidator()
    {
        RuleFor(request => request)
            .Must(request =>
                request.Category is not null || request.Priority is not null)
            .WithMessage("At least one classification field must be provided.");

        RuleFor(request => request.Category)
            .NotEmpty()
            .When(request => request.Category is not null);

        RuleFor(request => request.Priority)
            .Must(priority => priority is null ||
                new[] { "Low", "Medium", "High" }.Contains(
                    priority,
                    StringComparer.OrdinalIgnoreCase))
            .WithMessage("Priority must be Low, Medium, or High.");
    }
}
