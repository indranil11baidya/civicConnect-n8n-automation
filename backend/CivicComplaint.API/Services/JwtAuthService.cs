
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CivicComplaint.API.Services;

public sealed class JwtAuthService(
    IAuthRepository authRepository,
    IComplaintRepository complaintRepository,
    IDepartmentRepository departmentRepository,
    IPasswordHasher<UserAccount> passwordHasher,
    IOptions<JwtSettings> jwtSettings,
    IOptions<AdminBootstrapSettings> adminBootstrapSettings) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;

    private readonly string _adminBootstrapToken =
        adminBootstrapSettings.Value.Token ?? string.Empty;

    public async Task<AuthResponse?> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();

        var user = new UserAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = request.FullName.Trim(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            Role = UserRoles.Citizen
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            request.Password);

        var created = await authRepository.CreateAsync(
            user,
            cancellationToken);

        return created ? CreateAuthResponse(user) : null;
    }

    public async Task<AuthResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        var user = await authRepository.GetByEmailAsync(
            normalizedEmail,
            cancellationToken);

        if (user is null ||
            passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return CreateAuthResponse(user);
    }

    public async Task<IReadOnlyList<StaffMemberDto>> GetDepartmentStaffAsync(
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var staff = await authRepository.GetDepartmentStaffAsync(
            departmentId,
            cancellationToken);

        return staff.Select(user => new StaffMemberDto(
            user.Id,
            user.FullName,
            user.Email,
            user.DepartmentId)).ToList();
    }

    public async Task<IReadOnlyList<ManagedUserDto>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await authRepository.GetManagedUsersAsync(
            cancellationToken);

        var departments = await departmentRepository.GetAllActiveAsync(
            cancellationToken);

        var departmentNames = departments.ToDictionary(
            department => department.Id,
            department => department.Name,
            StringComparer.Ordinal);

        return users.Select(user => new ManagedUserDto(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.DepartmentId,
            user.DepartmentId is not null &&
                departmentNames.TryGetValue(user.DepartmentId, out var name)
                    ? name
                    : null)).ToList();
    }

    public async Task<IReadOnlyList<DepartmentOptionDto>> GetActiveDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        var departments = await departmentRepository.GetAllActiveAsync(
            cancellationToken);

        return departments.Select(department => new DepartmentOptionDto(
            department.Id,
            department.Name)).ToList();
    }

    public async Task<UserProvisioningResult> CreateManagedUserAsync(
        CreateManagedUserRequest request,
        CancellationToken cancellationToken = default)
    {
        // Allow only the supported managed account roles.
        if (request.Role is not UserRoles.Admin
            and not UserRoles.DepartmentStaff
            and not UserRoles.AutomationService)
        {
            return new UserProvisioningResult(
                UserProvisioningOutcome.InvalidRole);
        }

        string? departmentName = null;

        // Department staff must belong to a valid active department.
        if (request.Role == UserRoles.DepartmentStaff)
        {
            var department = string.IsNullOrWhiteSpace(request.DepartmentId)
                ? null
                : (await departmentRepository.GetAllActiveAsync(
                    cancellationToken))
                    .FirstOrDefault(candidate =>
                        candidate.Id == request.DepartmentId);

            if (department is null)
            {
                return new UserProvisioningResult(
                    UserProvisioningOutcome.InvalidDepartment);
            }

            departmentName = department.Name;
        }
        // Admin and AutomationService must not have a department.
        else if (!string.IsNullOrWhiteSpace(request.DepartmentId))
        {
            return new UserProvisioningResult(
                UserProvisioningOutcome.InvalidDepartment);
        }

        var user = CreateUser(
            request.FullName,
            request.Email,
            request.Password,
            request.Role,
            request.Role == UserRoles.DepartmentStaff
                ? request.DepartmentId
                : null);

        if (!await authRepository.CreateAsync(
            user,
            cancellationToken))
        {
            return new UserProvisioningResult(
                UserProvisioningOutcome.EmailAlreadyExists);
        }

        return new UserProvisioningResult(
            UserProvisioningOutcome.Created,
            ToManagedUserDto(user, departmentName));
    }

    public async Task<AdminBootstrapResult> BootstrapFirstAdminAsync(
        BootstrapAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        var expectedToken = Encoding.UTF8.GetBytes(
            _adminBootstrapToken);

        var suppliedToken = Encoding.UTF8.GetBytes(
            request.BootstrapToken);

        if (expectedToken.Length < 32)
        {
            return new AdminBootstrapResult(
                AdminBootstrapOutcome.NotConfigured);
        }

        if (expectedToken.Length != suppliedToken.Length ||
            !CryptographicOperations.FixedTimeEquals(
                expectedToken,
                suppliedToken))
        {
            return new AdminBootstrapResult(
                AdminBootstrapOutcome.InvalidToken);
        }

        if (await authRepository.HasAnyAdminAsync(cancellationToken))
        {
            return new AdminBootstrapResult(
                AdminBootstrapOutcome.AlreadyInitialized);
        }

        var user = CreateUser(
            request.FullName,
            request.Email,
            request.Password,
            UserRoles.Admin,
            null);

        if (!await authRepository.CreateFirstAdminAsync(
            user,
            cancellationToken))
        {
            if (await authRepository.HasAnyAdminAsync(cancellationToken))
            {
                return new AdminBootstrapResult(
                    AdminBootstrapOutcome.AlreadyInitialized);
            }

            var existing = await authRepository.GetByEmailAsync(
                user.NormalizedEmail,
                cancellationToken);

            return existing is not null
                ? new AdminBootstrapResult(
                    AdminBootstrapOutcome.EmailAlreadyExists)
                : new AdminBootstrapResult(
                    AdminBootstrapOutcome.AlreadyInitialized);
        }

        return new AdminBootstrapResult(
            AdminBootstrapOutcome.Created,
            CreateAuthResponse(user));
    }

    public async Task<StaffMutationResult> UpdateDepartmentStaffAsync(
        string userId,
        UpdateManagedStaffRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await authRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null || user.Role != UserRoles.DepartmentStaff)
        {
            return new StaffMutationResult(
                StaffMutationOutcome.NotFound);
        }

        var departments = await departmentRepository.GetAllActiveAsync(
            cancellationToken);

        var department = departments.FirstOrDefault(
            candidate => candidate.Id == request.DepartmentId);

        if (department is null)
        {
            return new StaffMutationResult(
                StaffMutationOutcome.InvalidDepartment);
        }

        var assignmentsCleared = 0L;

        if (!string.Equals(
            user.DepartmentId,
            department.Id,
            StringComparison.Ordinal))
        {
            assignmentsCleared =
                await complaintRepository.UnassignStaffAsync(
                    user.Id,
                    cancellationToken);
        }

        user.FullName = request.FullName.Trim();
        user.DepartmentId = department.Id;

        if (!await authRepository.UpdateStaffAsync(
            user,
            cancellationToken))
        {
            return new StaffMutationResult(
                StaffMutationOutcome.NotFound,
                AssignmentsCleared: assignmentsCleared);
        }

        return new StaffMutationResult(
            StaffMutationOutcome.Updated,
            ToManagedUserDto(user, department.Name),
            assignmentsCleared);
    }

    public async Task<StaffMutationResult> DeleteDepartmentStaffAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await authRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null || user.Role != UserRoles.DepartmentStaff)
        {
            return new StaffMutationResult(
                StaffMutationOutcome.NotFound);
        }

        var assignmentsCleared =
            await complaintRepository.UnassignStaffAsync(
                user.Id,
                cancellationToken);

        var deleted = await authRepository.DeleteStaffAsync(
            user.Id,
            cancellationToken);

        return deleted
            ? new StaffMutationResult(
                StaffMutationOutcome.Deleted,
                AssignmentsCleared: assignmentsCleared)
            : new StaffMutationResult(
                StaffMutationOutcome.NotFound,
                AssignmentsCleared: assignmentsCleared);
    }

    private UserAccount CreateUser(
        string fullName,
        string email,
        string password,
        string role,
        string? departmentId)
    {
        var trimmedEmail = email.Trim();

        var user = new UserAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = fullName.Trim(),
            Email = trimmedEmail,
            NormalizedEmail = trimmedEmail.ToUpperInvariant(),
            Role = role,
            DepartmentId = departmentId
        };

        user.PasswordHash = passwordHasher.HashPassword(
            user,
            password);

        return user;
    }

    private static ManagedUserDto ToManagedUserDto(
        UserAccount user,
        string? departmentName) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.DepartmentId,
            departmentName);

    private AuthResponse CreateAuthResponse(UserAccount user)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddHours(1);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString("N"))
        };

        if (!string.IsNullOrWhiteSpace(user.DepartmentId))
        {
            claims =
            [
                .. claims,
                new Claim("departmentId", user.DepartmentId)
            ];
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_jwtSettings.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiresAt,
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.DepartmentId);
    }
}
