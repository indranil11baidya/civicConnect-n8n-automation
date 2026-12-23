
using CivicComplaint.Application.DTOs.Complaints;
using FluentValidation;

namespace CivicComplaint.Application.Features.Complaints.Validators;

public class UpdateComplaintValidator : AbstractValidator<UpdateComplaintRequest>
{
    public UpdateComplaintValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(2000);

        RuleFor(x => x.Category)
            .NotEmpty();

        RuleFor(x => x.Priority)
            .NotEmpty()
            .Must(x => new[] { "Low", "Medium", "High" }
                .Contains(x, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Priority must be Low, Medium, or High.");

        RuleFor(x => x.Location)
            .NotNull();
    }
}
