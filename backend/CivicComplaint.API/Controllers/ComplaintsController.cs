
using CivicComplaint.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Domain.Constants;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CivicComplaint.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ComplaintsController : ControllerBase
{
    private readonly IComplaintService _complaintService;

    public ComplaintsController(IComplaintService complaintService)
    {
        _complaintService = complaintService;
    }

    // GET: api/complaints
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        [FromQuery] string? priority = null,
        [FromQuery] string? departmentId = null,
        CancellationToken cancellationToken = default)
    {
        // Basic pagination validation
        if (page < 1)
        {
            return BadRequest("Page must be greater than or equal to 1.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Page size must be between 1 and 100.");
        }

        var result = await _complaintService.GetPagedAsync(
            page,
            pageSize,
            status,
            priority,
            departmentId,
            cancellationToken);

        return Ok(result);
    }

    // GET: api/complaints/{id}
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.GetByIdForUserAsync(
            id,
            GetRole(),
            GetUserId(),
            GetDepartmentId(),
            cancellationToken);

        if (result.Outcome != ComplaintResourceOutcome.Found)
        {
            return NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            });
        }

        return Ok(result.Complaint);
    }

    [HttpGet("overdue")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<IReadOnlyList<ComplaintDto>>> GetOverdue(
    CancellationToken cancellationToken)
    {
        var complaints = await _complaintService.GetOverdueAsync(
            cancellationToken);

        return Ok(complaints);
    }

    [HttpGet("my")]
    [Authorize(Roles = UserRoles.Citizen)]
    [ProducesResponseType(typeof(IReadOnlyList<ComplaintDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMy(
        CancellationToken cancellationToken)
    {
        var complaints = await _complaintService.GetMyComplaintsAsync(
            GetUserId(),
            cancellationToken);
        return Ok(complaints);
    }

    [HttpGet("track/{ticket}")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Track(
        string ticket,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.GetByTicketNumberForUserAsync(
            ticket,
            GetRole(),
            GetUserId(),
            GetDepartmentId(),
            cancellationToken);

        return result.Outcome == ComplaintResourceOutcome.Found
            ? Ok(result.Complaint)
            : NotFound(new { message = "Complaint was not found." });
    }

    // POST: api/complaints
    [HttpPost]
    [Authorize(Roles = UserRoles.Citizen)]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        request.CitizenId = GetUserId();
        var complaint = await _complaintService.CreateAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = complaint.Id },
            complaint);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        string id,
        [FromBody] UpdateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var complaint = await _complaintService.UpdateAsync(
            id,
            request,
            cancellationToken);

        if (complaint is null)
        {
            return NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            });
        }

        return Ok(complaint);
    }

    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Patch(
        string id,
        [FromBody] PatchComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var complaint = await _complaintService.PatchAsync(
            id,
            request,
            cancellationToken);

        if (complaint is null)
        {
            return NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            });
        }

        return Ok(complaint);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken)
    {
        var deleted = await _complaintService.DeleteAsync(
            id,
            cancellationToken);

        if (!deleted)
        {
            return NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            });
        }

        return NoContent();
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = UserRoles.DepartmentStaffOrAdmin)]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateStatus(
        string id,
        [FromBody] UpdateComplaintStatusRequest request,
        CancellationToken cancellationToken)
    {
        var role = GetRole();
        var departmentId = GetDepartmentId();
        var result = await _complaintService.UpdateStatusAsync(
            id,
            request,
            role,
            departmentId,
            cancellationToken);

        return result.Outcome switch
        {
            ComplaintOperationOutcome.Succeeded => Ok(result.Complaint),
            ComplaintOperationOutcome.Forbidden => Forbid(),
            ComplaintOperationOutcome.NotFound => NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            }),
            _ => throw new InvalidOperationException(
                "Unknown complaint status update outcome.")
        };
    }

    [HttpPatch("{id}/classification")]
    [Authorize(Roles =
    UserRoles.DepartmentStaffOrAdmin + "," + UserRoles.AutomationService)]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateClassification(
        string id,
        [FromBody] UpdateComplaintClassificationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.UpdateClassificationAsync(
            id,
            request,
            GetRole(),
            GetDepartmentId(),
            cancellationToken);

        return result.Outcome switch
        {
            ComplaintOperationOutcome.Succeeded => Ok(result.Complaint),
            ComplaintOperationOutcome.Forbidden => Forbid(),
            ComplaintOperationOutcome.NotFound => NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            }),
            _ => throw new InvalidOperationException(
                "Unknown complaint classification update outcome.")
        };
    }

    [HttpPatch("{id}/assign")]
    [Authorize(Roles = UserRoles.DepartmentStaffOrAdmin)]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(
        string id,
        [FromBody] AssignComplaintRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.AssignStaffAsync(
            id,
            request.StaffId,
            GetRole(),
            GetDepartmentId(),
            cancellationToken);

        return result.Outcome switch
        {
            ComplaintOperationOutcome.Succeeded => Ok(result.Complaint),
            ComplaintOperationOutcome.Forbidden => Forbid(),
            ComplaintOperationOutcome.NotFound => NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            }),
            ComplaintOperationOutcome.InvalidAssignee => BadRequest(new ProblemDetails
            {
                Title = "The selected staff member is not in this complaint's department.",
                Status = StatusCodes.Status400BadRequest
            }),
            _ => throw new InvalidOperationException(
                "Unknown complaint assignment outcome.")
        };
    }

    [HttpPost("{id}/resolve")]
    [Authorize(Roles = UserRoles.DepartmentStaffOrAdmin)]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Resolve(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await _complaintService.UpdateStatusAsync(
            id,
            new UpdateComplaintStatusRequest
            {
                Status = ComplaintStatuses.Resolved
            },
            GetRole(),
            GetDepartmentId(),
            cancellationToken);

        return result.Outcome switch
        {
            ComplaintOperationOutcome.Succeeded => Ok(result.Complaint),
            ComplaintOperationOutcome.Forbidden => Forbid(),
            ComplaintOperationOutcome.NotFound => NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            }),
            _ => throw new InvalidOperationException(
                "Unknown complaint resolution outcome.")
        };
    }

    [HttpPatch("{id}/ai-classification-review")]
    [Authorize(Roles = UserRoles.AutomationService)]
    public async Task<IActionResult> SubmitClassificationForReview(
    string id,
    [FromBody] UpdateComplaintClassificationRequest request,
    CancellationToken cancellationToken)
    {
        var result = await _complaintService.SubmitClassificationForReviewAsync(
            id,
            request,
            GetRole(),
            cancellationToken);

        return result.Outcome switch
        {
            ComplaintOperationOutcome.Succeeded => Ok(result.Complaint),

            ComplaintOperationOutcome.Forbidden => Forbid(),

            ComplaintOperationOutcome.NotFound => NotFound(new
            {
                message = $"Complaint with ID '{id}' was not found."
            }),

            _ => throw new InvalidOperationException(
                "Unknown classification review submission outcome.")
        };
    }

    private string GetRole() =>
        User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

    private string GetUserId() =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub) ??
        User.FindFirstValue(ClaimTypes.NameIdentifier) ??
        string.Empty;

    private string? GetDepartmentId() =>
        User.FindFirstValue("departmentId");
}
