
using CivicComplaint.Application.Features.Complaints.Services;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Application.Validators.Complaints;
using CivicComplaint.Infrastructure.Persistence.Repositories;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using CivicComplaint.Application.Features.Departments.Services;

namespace CivicComplaint.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        // Repository registration
        services.AddScoped<IComplaintRepository, ComplaintRepository>();

        // Application service registration
        services.AddScoped<IComplaintService, ComplaintService>();

        // Register FluentValidation validators
        services.AddValidatorsFromAssemblyContaining<CreateComplaintRequestValidator>();

// SLA calculation service
services.AddScoped<SlaCalculationService>();

        // Repository registration
services.AddScoped<IComplaintRepository, ComplaintRepository>();
services.AddScoped<IDepartmentRepository, DepartmentRepository>();
services.AddScoped<IAuthRepository, AuthRepository>();

       // Application services
services.AddScoped<DepartmentAssignmentService>();
services.AddScoped<SlaCalculationService>();
services.AddScoped<IComplaintService, ComplaintService>();
        
        return services;
    }
}
