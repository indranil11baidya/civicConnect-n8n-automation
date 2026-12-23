using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicComplaint.API.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("signup")]
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthResponse>> SignUp(
        [FromBody] SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.SignUpAsync(request, cancellationToken);
        if (result is null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "An account with this email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        return Ok(result);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        if (result is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid email or password.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        return Ok(result);
    }

    [HttpPost("bootstrap-admin")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AuthResponse>> BootstrapAdmin(
        [FromBody] BootstrapAdminRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.BootstrapFirstAdminAsync(
            request,
            cancellationToken);

        return result.Outcome switch
        {
            AdminBootstrapOutcome.Created => Ok(result.Session),
            AdminBootstrapOutcome.NotConfigured => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails
                {
                    Title = "First administrator setup is not configured.",
                    Status = StatusCodes.Status503ServiceUnavailable
                }),
            AdminBootstrapOutcome.InvalidToken => Unauthorized(new ProblemDetails
            {
                Title = "The administrator setup token is invalid.",
                Status = StatusCodes.Status401Unauthorized
            }),
            AdminBootstrapOutcome.EmailAlreadyExists => Conflict(new ProblemDetails
            {
                Title = "An account with this email already exists.",
                Status = StatusCodes.Status409Conflict
            }),
            AdminBootstrapOutcome.AlreadyInitialized => Conflict(new ProblemDetails
            {
                Title = "An administrator has already been created.",
                Status = StatusCodes.Status409Conflict
            }),
            _ => throw new InvalidOperationException(
                "Unknown first-admin bootstrap outcome.")
        };
    }
}
