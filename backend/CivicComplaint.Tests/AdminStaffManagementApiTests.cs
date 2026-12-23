using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Tests;

public sealed class AdminStaffManagementApiTests
{
    [Fact]
    public async Task Admin_CanEditStaffAndDepartmentChangeClearsAssignmentsAndOldToken()
    {
        using var factory = CreateFactoryWithDepartments();
        var staffToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        var staff = await factory.AuthRepository.GetByEmailAsync("STAFF@EXAMPLE.COM");
        var adminToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        factory.ComplaintRepository.Add(new Complaint
        {
            Id = "assigned-complaint",
            TicketNumber = "CCM-ASSIGNED",
            CitizenId = "citizen-1",
            Title = "Assigned complaint",
            Description = "Complaint assigned to this staff account.",
            Category = "Road",
            Priority = "Medium",
            Status = ComplaintStatuses.InProgress,
            DepartmentId = "sanitation",
            AssignedStaffId = staff!.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        using var client = factory.CreateClient();
        using var request = AuthorizedRequest(
            HttpMethod.Patch,
            $"/api/admin/users/{staff.Id}",
            adminToken);
        request.Content = JsonContent.Create(new UpdateManagedStaffRequest
        {
            FullName = "Updated Staff",
            DepartmentId = "water"
        });

        using var updated = await client.SendAsync(request);
        using var oldTokenRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/staff/complaints",
            staffToken);
        using var oldTokenResponse = await client.SendAsync(oldTokenRequest);

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedStaff = await updated.Content.ReadFromJsonAsync<ManagedUserDto>();
        Assert.NotNull(updatedStaff);
        Assert.Equal("Updated Staff", updatedStaff.FullName);
        Assert.Equal("water", updatedStaff.DepartmentId);
        Assert.Equal(
            "Water Supply",
            updatedStaff.DepartmentName);
        Assert.Null(
            factory.ComplaintRepository.Find("assigned-complaint")?.AssignedStaffId);
        Assert.Equal(HttpStatusCode.Unauthorized, oldTokenResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDeleteStaffAndDeletionClearsAssignmentsAndRevokesToken()
    {
        using var factory = CreateFactoryWithDepartments();
        var staffToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        var staff = await factory.AuthRepository.GetByEmailAsync("STAFF@EXAMPLE.COM");
        var adminToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);
        factory.ComplaintRepository.Add(new Complaint
        {
            Id = "assigned-complaint",
            TicketNumber = "CCM-ASSIGNED",
            CitizenId = "citizen-1",
            Title = "Assigned complaint",
            Description = "Complaint assigned to this staff account.",
            Category = "Road",
            Priority = "Medium",
            Status = ComplaintStatuses.Submitted,
            DepartmentId = "sanitation",
            AssignedStaffId = staff!.Id
        });
        using var client = factory.CreateClient();

        using var deleted = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Delete,
            $"/api/admin/users/{staff.Id}",
            adminToken));
        using var staffRequest = AuthorizedRequest(
            HttpMethod.Get,
            "/api/staff/complaints",
            staffToken);
        using var staffResponse = await client.SendAsync(staffRequest);
        using var adminDeleteRequest = AuthorizedRequest(
            HttpMethod.Delete,
            $"/api/admin/users/{(await factory.AuthRepository.GetByEmailAsync("ADMIN@EXAMPLE.COM"))!.Id}",
            adminToken);
        using var adminDeleteResponse = await client.SendAsync(adminDeleteRequest);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await factory.AuthRepository.GetByEmailAsync("STAFF@EXAMPLE.COM"));
        Assert.Null(
            factory.ComplaintRepository.Find("assigned-complaint")?.AssignedStaffId);
        Assert.Equal(HttpStatusCode.Unauthorized, staffResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, adminDeleteResponse.StatusCode);
    }

    private static ApiTestFactory CreateFactoryWithDepartments()
    {
        var factory = new ApiTestFactory();
        factory.DepartmentRepository.Add(new Department
        {
            Id = "sanitation",
            Name = "Sanitation",
            Code = "SAN",
            IsActive = true
        });
        factory.DepartmentRepository.Add(new Department
        {
            Id = "water",
            Name = "Water Supply",
            Code = "WAT",
            IsActive = true
        });
        return factory;
    }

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
}
