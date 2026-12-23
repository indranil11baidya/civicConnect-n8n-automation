using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CivicComplaint.Tests;

public sealed class AuthApiTests
{
    [Fact]
    public async Task SignUp_ReturnsCitizenJwt_AndIgnoresSubmittedRole()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                fullName = "Test Citizen",
                email = "citizen@example.com",
                password = "ValidTestPassword123!",
                role = UserRoles.Admin,
                departmentId = "department-1"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal(UserRoles.Citizen, auth.Role);
        Assert.Null(auth.DepartmentId);
        Assert.Equal("Bearer", auth.TokenType);
        Assert.True(auth.ExpiresAt > DateTimeOffset.UtcNow);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth.AccessToken);
        Assert.Contains(
            jwt.Claims,
            claim => claim.Type == ClaimTypes.Role &&
                claim.Value == UserRoles.Citizen);

        var storedUser = await factory.AuthRepository.GetByEmailAsync(
            "CITIZEN@EXAMPLE.COM");
        Assert.NotNull(storedUser);
        Assert.NotEqual("ValidTestPassword123!", storedUser.PasswordHash);
        Assert.Equal(UserRoles.Citizen, storedUser.Role);
        Assert.Null(storedUser.DepartmentId);
    }

    [Fact]
    public async Task SignUp_WithDuplicateEmailIgnoringCase_ReturnsConflict()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var request = new
        {
            fullName = "Test Citizen",
            email = "citizen@example.com",
            password = "ValidTestPassword123!"
        };

        using var firstResponse =
            await client.PostAsJsonAsync("/api/auth/signup", request);
        using var duplicateResponse = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                request.fullName,
                email = "CITIZEN@example.com",
                request.password
            });

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task Register_IsAnAliasForSignup()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                fullName = "Registered Citizen",
                email = "registered@example.com",
                password = "ValidTestPassword123!"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal(UserRoles.Citizen, auth.Role);
    }

    [Fact]
    public async Task SignUp_WithInvalidEmailOrShortPassword_ReturnsBadRequest()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var invalidEmail = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                fullName = "Test Citizen",
                email = "not-an-email",
                password = "ValidTestPassword123!"
            });
        using var shortPassword = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                fullName = "Test Citizen",
                email = "citizen@example.com",
                password = "short"
            });

        Assert.Equal(HttpStatusCode.BadRequest, invalidEmail.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentialsAndDifferentEmailCase_ReturnsJwt()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var signup = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                fullName = "Test Citizen",
                email = "citizen@example.com",
                password = "ValidTestPassword123!"
            });

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "CITIZEN@example.com",
                password = "ValidTestPassword123!"
            });

        Assert.Equal(HttpStatusCode.OK, signup.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Equal(UserRoles.Citizen, auth.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownEmail_ReturnsUnauthorized()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var signup = await client.PostAsJsonAsync(
            "/api/auth/signup",
            new
            {
                fullName = "Test Citizen",
                email = "citizen@example.com",
                password = "ValidTestPassword123!"
            });
        using var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "citizen@example.com",
                password = "WrongPassword123!"
            });
        using var unknownEmail = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "missing@example.com",
                password = "ValidTestPassword123!"
            });

        Assert.Equal(HttpStatusCode.OK, signup.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidRequest_ReturnsBadRequest()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "not-an-email", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedComplaintEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/Complaints");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_ListsAuthAndStatusEndpointsWithBearerSecurity()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        var paths = root.GetProperty("paths");
        var schemas = root.GetProperty("components")
            .GetProperty("securitySchemes");

        Assert.True(paths.TryGetProperty("/api/auth/signup", out _));
        Assert.True(paths.TryGetProperty("/api/auth/register", out _));
        Assert.True(paths.TryGetProperty("/api/auth/login", out _));
        Assert.True(paths.TryGetProperty("/api/auth/bootstrap-admin", out _));
        Assert.True(paths.TryGetProperty("/api/Complaints/my", out _));
        Assert.True(paths.TryGetProperty("/api/Complaints/track/{ticket}", out _));
        Assert.True(paths.TryGetProperty("/api/staff/complaints", out _));
        Assert.True(paths.TryGetProperty("/api/Complaints/{id}/assign", out _));
        Assert.True(paths.TryGetProperty("/api/Complaints/{id}/resolve", out _));
        Assert.True(paths.TryGetProperty(
            "/api/Complaints/{id}/status",
            out _));
        Assert.True(paths.TryGetProperty("/api/admin/dashboard", out _));
        Assert.True(paths.TryGetProperty("/api/admin/users", out _));
        Assert.True(
            paths.TryGetProperty("/api/admin/users/{id}", out var staffManagement));
        Assert.True(staffManagement.TryGetProperty("patch", out _));
        Assert.True(staffManagement.TryGetProperty("delete", out _));
        Assert.True(paths.TryGetProperty("/api/admin/departments", out _));
        Assert.True(schemas.TryGetProperty("Bearer", out _));
    }

    internal static async Task<string> CreateTokenForUserAsync(
        ApiTestFactory factory,
        string email,
        string role,
        string? departmentId)
    {
        var user = new UserAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = "Provisioned Test User",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            Role = role,
            DepartmentId = departmentId
        };
        user.PasswordHash = new PasswordHasher<UserAccount>()
            .HashPassword(user, "ValidTestPassword123!");

        Assert.True(await factory.AuthRepository.CreateAsync(user));

        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email,
                password = "ValidTestPassword123!"
            });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth.AccessToken;
    }
}
