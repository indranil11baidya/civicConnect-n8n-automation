using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CivicComplaint.Tests;

public sealed class AdminProvisioningApiTests
{
    [Fact]
    public async Task Bootstrap_CreatesFirstAdminAndDisablesSubsequentBootstrap()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var request = new BootstrapAdminRequest
        {
            FullName = "Initial Admin",
            Email = "admin@example.com",
            Password = "ValidTestPassword123!",
            BootstrapToken = ApiTestFactory.TestBootstrapToken
        };

        using var created = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-admin",
            request);
        using var repeated = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-admin",
            request with { Email = "second-admin@example.com" });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        var session = await created.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(session);
        Assert.Equal(UserRoles.Admin, session.Role);
        var stored = await factory.AuthRepository.GetByEmailAsync(
            "ADMIN@EXAMPLE.COM");
        Assert.NotNull(stored);
        Assert.Equal(UserRoles.Admin, stored.Role);
        Assert.NotEqual(request.Password, stored.PasswordHash);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(session.AccessToken);
        Assert.Contains(
            token.Claims,
            claim => claim.Type == ClaimTypes.Role &&
                claim.Value == UserRoles.Admin);
    }

    [Fact]
    public async Task Bootstrap_RequiresConfiguredSecretAndRejectsInvalidToken()
    {
        using var unconfiguredFactory = new ApiTestFactory
        {
            BootstrapToken = null
        };
        using var unconfiguredClient = unconfiguredFactory.CreateClient();
        using var unavailable = await unconfiguredClient.PostAsJsonAsync(
            "/api/auth/bootstrap-admin",
            ValidBootstrapRequest());

        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        using var invalidToken = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-admin",
            ValidBootstrapRequest() with
            {
                BootstrapToken = "wrong-token-value-at-least-thirty-two-bytes"
            });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidToken.StatusCode);
        Assert.Null(await factory.AuthRepository.GetByEmailAsync("ADMIN@EXAMPLE.COM"));
    }

    [Fact]
    public async Task Bootstrap_RejectsWhenAnAdminAlreadyExists()
    {
        using var factory = new ApiTestFactory();
        await AddUserAsync(factory, "existing-admin@example.com", UserRoles.Admin, null);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/bootstrap-admin",
            ValidBootstrapRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateDepartmentStaffAndListManagedAccounts()
    {
        using var factory = new ApiTestFactory();
        factory.DepartmentRepository.Add(new Department
        {
            Id = "sanitation",
            Name = "Sanitation",
            Code = "SAN",
            IsActive = true
        });
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        using var client = factory.CreateClient();

        using var createRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/admin/users",
            token);
        createRequest.Content = JsonContent.Create(new CreateManagedUserRequest
        {
            FullName = "Department Staff",
            Email = "staff@example.com",
            Password = "ValidTestPassword123!",
            Role = UserRoles.DepartmentStaff,
            DepartmentId = "sanitation"
        });
        using var created = await client.SendAsync(createRequest);
        using var list = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/admin/users",
            token));
        using var departments = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/admin/departments",
            token));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(HttpStatusCode.OK, departments.StatusCode);
        var managedUsers = await list.Content.ReadFromJsonAsync<List<ManagedUserDto>>();
        Assert.NotNull(managedUsers);
        Assert.Equal(2, managedUsers.Count);
        var staff = Assert.Single(
            managedUsers,
            user => user.Email == "staff@example.com");
        Assert.Equal(UserRoles.DepartmentStaff, staff.Role);
        Assert.Equal("Sanitation", staff.DepartmentName);
        var storedUser = await factory.AuthRepository.GetByEmailAsync(
            "STAFF@EXAMPLE.COM");
        Assert.NotNull(storedUser);
        Assert.NotEqual("ValidTestPassword123!", storedUser.PasswordHash);
        var activeDepartments =
            await departments.Content.ReadFromJsonAsync<List<DepartmentOptionDto>>();
        Assert.NotNull(activeDepartments);
        Assert.Contains(activeDepartments, department => department.Id == "sanitation");
    }

    [Fact]
    public async Task Admin_CanCreateAnotherAdminWithoutDepartment()
    {
        using var factory = new ApiTestFactory();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        using var client = factory.CreateClient();
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/admin/users",
            token);
        request.Content = JsonContent.Create(new CreateManagedUserRequest
        {
            FullName = "Second Admin",
            Email = "second-admin@example.com",
            Password = "ValidTestPassword123!",
            Role = UserRoles.Admin,
            DepartmentId = null
        });

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ManagedUserDto>();
        Assert.NotNull(created);
        Assert.Equal(UserRoles.Admin, created.Role);
        Assert.Null(created.DepartmentId);
    }

    [Fact]
    public async Task Admin_CanCreateAutomationServiceWithoutDepartmentAndListIt()
    {
        using var factory = new ApiTestFactory();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        using var client = factory.CreateClient();
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/admin/users",
            token);
        request.Content = JsonContent.Create(new CreateManagedUserRequest
        {
            FullName = "Complaint Classifier",
            Email = "classifier@example.com",
            Password = "ValidTestPassword123!",
            Role = UserRoles.AutomationService
        });

        using var response = await client.SendAsync(request);
        using var list = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/admin/users",
            token));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ManagedUserDto>();
        Assert.NotNull(created);
        Assert.Equal(UserRoles.AutomationService, created.Role);
        Assert.Null(created.DepartmentId);
        var users = await list.Content.ReadFromJsonAsync<List<ManagedUserDto>>();
        Assert.NotNull(users);
        Assert.Contains(
            users,
            user => user.Role == UserRoles.AutomationService &&
                user.Email == "classifier@example.com");
    }

    [Fact]
    public async Task ManagedUserCreation_RejectsInvalidDepartmentAndNonAdmins()
    {
        using var factory = new ApiTestFactory();
        var adminToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        var citizenToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);
        using var client = factory.CreateClient();

        using var invalidDepartmentRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/admin/users",
            adminToken);
        invalidDepartmentRequest.Content = JsonContent.Create(new CreateManagedUserRequest
        {
            FullName = "Staff User",
            Email = "staff@example.com",
            Password = "ValidTestPassword123!",
            Role = UserRoles.DepartmentStaff,
            DepartmentId = "missing-department"
        });
        using var invalidDepartment = await client.SendAsync(invalidDepartmentRequest);

        using var forbiddenRequest = AuthorizedRequest(
            HttpMethod.Post,
            "/api/admin/users",
            citizenToken);
        forbiddenRequest.Content = JsonContent.Create(new CreateManagedUserRequest
        {
            FullName = "Unauthorized Admin",
            Email = "unauthorized@example.com",
            Password = "ValidTestPassword123!",
            Role = UserRoles.Admin
        });
        using var forbidden = await client.SendAsync(forbiddenRequest);

        Assert.Equal(HttpStatusCode.BadRequest, invalidDepartment.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Null(
            await factory.AuthRepository.GetByEmailAsync("STAFF@EXAMPLE.COM"));
    }

    private static BootstrapAdminRequest ValidBootstrapRequest() => new()
    {
        FullName = "Initial Admin",
        Email = "admin@example.com",
        Password = "ValidTestPassword123!",
        BootstrapToken = ApiTestFactory.TestBootstrapToken
    };

    private static HttpRequestMessage AuthorizedRequest(
        HttpMethod method,
        string uri,
        string token)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);
        return request;
    }

    private static async Task<UserAccount> AddUserAsync(
        ApiTestFactory factory,
        string email,
        string role,
        string? departmentId)
    {
        var user = new UserAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = "Test User",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            Role = role,
            DepartmentId = departmentId
        };
        user.PasswordHash = new PasswordHasher<UserAccount>()
            .HashPassword(user, "ValidTestPassword123!");
        Assert.True(await factory.AuthRepository.CreateAsync(user));
        return user;
    }
}
