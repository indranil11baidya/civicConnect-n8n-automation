using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicComplaint.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.Admin)]
[Route("api/admin")]
public sealed class AdminController(
    IComplaintService complaintService,
    IAuthService authService) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType(typeof(IReadOnlyList<ManagedUserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ManagedUserDto>>> GetUsers(
        CancellationToken cancellationToken)
    {
        var users = await authService.GetManagedUsersAsync(cancellationToken);
        return Ok(users);
    }

    [HttpGet("departments")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentOptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentOptionDto>>> GetDepartments(
        CancellationToken cancellationToken)
    {
        var departments = await authService.GetActiveDepartmentsAsync(
            cancellationToken);
        return Ok(departments);
    }

    [HttpPost("users")]
    [ProducesResponseType(typeof(ManagedUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ManagedUserDto>> CreateUser(
        [FromBody] CreateManagedUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.CreateManagedUserAsync(
            request,
            cancellationToken);
        return result.Outcome switch
        {
            UserProvisioningOutcome.Created => CreatedAtAction(
                nameof(GetUsers),
                result.User),
            UserProvisioningOutcome.EmailAlreadyExists => Conflict(
                new ProblemDetails
                {
                    Title = "An account with this email already exists.",
                    Status = StatusCodes.Status409Conflict
                }),
            UserProvisioningOutcome.InvalidDepartment => BadRequest(
                new ProblemDetails
                {
                    Title = "Select a valid active department for department staff.",
                    Status = StatusCodes.Status400BadRequest
                }),
            UserProvisioningOutcome.InvalidRole => BadRequest(
                new ProblemDetails
                {
                    Title = "Only Admin, DepartmentStaff, and AutomationService accounts can be provisioned here.",
                    Status = StatusCodes.Status400BadRequest
                }),
            _ => throw new InvalidOperationException(
                "Unknown managed-user provisioning outcome.")
        };
    }

    [HttpPatch("users/{id}")]
    [ProducesResponseType(typeof(ManagedUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ManagedUserDto>> UpdateStaff(
        string id,
        [FromBody] UpdateManagedStaffRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.UpdateDepartmentStaffAsync(
            id,
            request,
            cancellationToken);
        return result.Outcome switch
        {
            StaffMutationOutcome.Updated => Ok(result.User),
            StaffMutationOutcome.InvalidDepartment => BadRequest(new ProblemDetails
            {
                Title = "Select a valid active department.",
                Status = StatusCodes.Status400BadRequest
            }),
            StaffMutationOutcome.NotFound => NotFound(new ProblemDetails
            {
                Title = "Department staff account was not found.",
                Status = StatusCodes.Status404NotFound
            }),
            _ => throw new InvalidOperationException(
                "Unknown staff update outcome.")
        };
    }

    [HttpDelete("users/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteStaff(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await authService.DeleteDepartmentStaffAsync(
            id,
            cancellationToken);
        return result.Outcome switch
        {
            StaffMutationOutcome.Deleted => NoContent(),
            StaffMutationOutcome.NotFound => NotFound(new ProblemDetails
            {
                Title = "Department staff account was not found.",
                Status = StatusCodes.Status404NotFound
            }),
            _ => throw new InvalidOperationException(
                "Unknown staff deletion outcome.")
        };
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ComplaintDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ComplaintDashboardDto>> GetDashboard(
        CancellationToken cancellationToken)
    {
        var dashboard = await complaintService.GetDashboardAsync(
            cancellationToken);
        return Ok(dashboard);
    }
}
