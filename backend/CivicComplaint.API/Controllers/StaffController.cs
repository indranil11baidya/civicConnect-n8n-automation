using System.Security.Claims;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Application.DTOs.Common;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicComplaint.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.DepartmentStaffOrAdmin)]
[Route("api/staff")]
public sealed class StaffController(
    IAuthService authService,
    IComplaintService complaintService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StaffMemberDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StaffMemberDto>>> GetStaff(
        [FromQuery] string? departmentId,
        CancellationToken cancellationToken)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == UserRoles.DepartmentStaff)
        {
            departmentId = User.FindFirstValue("departmentId");
            if (string.IsNullOrWhiteSpace(departmentId))
            {
                return Forbid();
            }
        }

        var staff = await authService.GetDepartmentStaffAsync(
            departmentId,
            cancellationToken);
        return Ok(staff);
    }

    [HttpGet("complaints")]
    [ProducesResponseType(typeof(PaginatedResult<ComplaintDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaginatedResult<ComplaintDto>>> GetComplaints(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        [FromQuery] string? priority = null,
        [FromQuery] string? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Page must be positive and page size must be between 1 and 100.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == UserRoles.DepartmentStaff)
        {
            departmentId = User.FindFirstValue("departmentId");
            if (string.IsNullOrWhiteSpace(departmentId))
            {
                return Forbid();
            }
        }

        var result = await complaintService.GetPagedAsync(
            page,
            pageSize,
            status,
            priority,
            departmentId,
            cancellationToken);
        return Ok(result);
    }
}
