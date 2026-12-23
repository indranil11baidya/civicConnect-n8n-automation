
using CivicComplaint.Application.DTOs.Complaints;
using FluentValidation;

namespace CivicComplaint.Application.Validators.Complaints;

public class CreateComplaintRequestValidator
    : AbstractValidator<CreateComplaintRequest>
{
    public CreateComplaintRequestValidator()
    {
        RuleFor(x => x.CitizenId)
            .NotEmpty()
            .WithMessage("Citizen ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Complaint title is required.")
            .MaximumLength(150)
            .WithMessage("Complaint title cannot exceed 150 characters.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Complaint description is required.")
            .MaximumLength(2000)
            .WithMessage("Complaint description cannot exceed 2000 characters.");

        RuleFor(x => x.Category)
            .NotEmpty()
            .WithMessage("Complaint category is required.");

        RuleFor(x => x.Priority)
            .Must(priority =>
                new[] { "Low", "Medium", "High" }
                    .Contains(priority))
            .WithMessage("Priority must be Low, Medium, or High.");

        RuleFor(x => x.Location)
            .NotNull()
            .WithMessage("Complaint location is required.");

        When(x => x.Location != null, () =>
        {
            RuleFor(x => x.Location.Address)
                .NotEmpty()
                .WithMessage("Address is required.");

            RuleFor(x => x.Location.City)
                .NotEmpty()
                .WithMessage("City is required.");

            RuleFor(x => x.Location.State)
                .NotEmpty()
                .WithMessage("State is required.");

            RuleFor(x => x.Location.PostalCode)
                .NotEmpty()
                .WithMessage("Postal code is required.");

            RuleFor(x => x.Location.Latitude)
                .InclusiveBetween(-90, 90)
                .WithMessage("Latitude must be between -90 and 90.");

            RuleFor(x => x.Location.Longitude)
                .InclusiveBetween(-180, 180)
                .WithMessage("Longitude must be between -180 and 180.");
        });
    }
}
