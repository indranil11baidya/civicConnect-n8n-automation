using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CivicComplaint.Application.DTOs.Auth;
using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Tests;

public sealed class ComplaintWorkflowApiTests
{
    [Fact]
    public async Task Citizen_CanCreateComplaintAndServerUsesAuthenticatedIdentity()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);
        var citizen = await factory.AuthRepository.GetByEmailAsync(
            "CITIZEN@EXAMPLE.COM");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/complaints")
        {
            Content = JsonContent.Create(new CreateComplaintRequest
            {
                CitizenId = "someone-else",
                Title = "Street light is out",
                Description = "The street light at the corner is not working.",
                Category = "Road",
                Priority = "High",
                Location = ValidLocation()
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        using var created = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var id = created.RootElement.GetProperty("id").GetString();
        Assert.NotNull(id);
        Assert.Equal(citizen!.Id, factory.ComplaintRepository.Find(id)!.CitizenId);
    }

    [Fact]
    public async Task CitizenMyComplaints_ReturnsOnlyAuthenticatedCitizensComplaints()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);
        var citizen = await factory.AuthRepository.GetByEmailAsync(
            "CITIZEN@EXAMPLE.COM");
        factory.ComplaintRepository.Add(CreateComplaint(
            "mine",
            "CCM-MINE",
            citizen!.Id,
            "sanitation"));
        factory.ComplaintRepository.Add(CreateComplaint(
            "theirs",
            "CCM-THEIRS",
            "another-citizen",
            "sanitation"));

        using var request = AuthorizedRequest(HttpMethod.Get, "/api/complaints/my", token);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.EnumerateArray().ToArray();
        Assert.Single(items);
        Assert.Equal("CCM-MINE", items[0].GetProperty("ticketNumber").GetString());
    }

    [Fact]
    public async Task GetComplaintAndTrack_AreRestrictedToOwnerOrAuthorizedStaff()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var ownerToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "owner@example.com",
            UserRoles.Citizen,
            null);
        var otherToken = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "other@example.com",
            UserRoles.Citizen,
            null);
        var owner = await factory.AuthRepository.GetByEmailAsync("OWNER@EXAMPLE.COM");
        factory.ComplaintRepository.Add(CreateComplaint(
            "complaint-1",
            "CCM-OWNER",
            owner!.Id,
            "sanitation"));

        using var ownDetails = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/complaints/complaint-1",
            ownerToken));
        using var otherDetails = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/complaints/complaint-1",
            otherToken));
        using var ownTrack = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/complaints/track/CCM-OWNER",
            ownerToken));
        using var otherTrack = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/complaints/track/CCM-OWNER",
            otherToken));

        Assert.Equal(HttpStatusCode.OK, ownDetails.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherDetails.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ownTrack.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherTrack.StatusCode);
    }

    [Fact]
    public async Task StaffComplaints_AreScopedToStaffDepartment()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        factory.ComplaintRepository.Add(CreateComplaint(
            "sanitation-1",
            "CCM-SAN",
            "citizen-1",
            "sanitation"));
        factory.ComplaintRepository.Add(CreateComplaint(
            "water-1",
            "CCM-WATER",
            "citizen-2",
            "water"));

        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/staff/complaints?departmentId=water",
            token);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Single(items);
        Assert.Equal("CCM-SAN", items[0].GetProperty("ticketNumber").GetString());
    }

    [Fact]
    public async Task StaffDirectory_ReturnsOnlyStaffInCallerDepartment()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        await AddUserAsync(factory, "sanitation-staff@example.com", UserRoles.DepartmentStaff, "sanitation");
        await AddUserAsync(factory, "water-staff@example.com", UserRoles.DepartmentStaff, "water");

        using var request = AuthorizedRequest(
            HttpMethod.Get,
            "/api/staff?departmentId=water",
            token);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var members = await response.Content.ReadFromJsonAsync<List<StaffMemberDto>>();
        Assert.NotNull(members);
        Assert.Equal(2, members.Count);
        Assert.All(members, member => Assert.Equal("sanitation", member.DepartmentId));
        Assert.Contains(
            members,
            member => member.Email == "sanitation-staff@example.com");
    }

    [Fact]
    public async Task DepartmentStaff_CanAssignOnlySameDepartmentStaff()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        var assignedStaff = await AddUserAsync(
            factory,
            "assigned@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        var wrongDepartmentStaff = await AddUserAsync(
            factory,
            "water-staff@example.com",
            UserRoles.DepartmentStaff,
            "water");
        factory.ComplaintRepository.Add(CreateComplaint(
            "complaint-1",
            "CCM-ASSIGN",
            "citizen-1",
            "sanitation"));

        using var success = await SendAssignAsync(
            client,
            token,
            "complaint-1",
            assignedStaff.Id);
        using var invalidAssignee = await SendAssignAsync(
            client,
            token,
            "complaint-1",
            wrongDepartmentStaff.Id);

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidAssignee.StatusCode);
        Assert.Equal(
            assignedStaff.Id,
            factory.ComplaintRepository.Find("complaint-1")?.AssignedStaffId);
    }

    [Fact]
    public async Task DepartmentStaff_CannotAssignComplaintOutsideTheirDepartment()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "water");
        var staff = await AddUserAsync(
            factory,
            "sanitation-staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        factory.ComplaintRepository.Add(CreateComplaint(
            "complaint-1",
            "CCM-ASSIGN",
            "citizen-1",
            "sanitation"));

        using var response = await SendAssignAsync(
            client,
            token,
            "complaint-1",
            staff.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(factory.ComplaintRepository.Find("complaint-1")?.AssignedStaffId);
    }

    [Fact]
    public async Task DepartmentStaff_CanResolveComplaintOnlyInOwnDepartment()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "sanitation");
        factory.ComplaintRepository.Add(CreateComplaint(
            "complaint-1",
            "CCM-RESOLVE",
            "citizen-1",
            "sanitation"));
        factory.ComplaintRepository.Add(CreateComplaint(
            "complaint-2",
            "CCM-OTHER",
            "citizen-2",
            "water"));

        using var resolved = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Post,
            "/api/complaints/complaint-1/resolve",
            token));
        using var forbidden = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Post,
            "/api/complaints/complaint-2/resolve",
            token));

        Assert.Equal(HttpStatusCode.OK, resolved.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Resolved,
            factory.ComplaintRepository.Find("complaint-1")?.Status);
        Assert.Equal(
            ComplaintStatuses.Submitted,
            factory.ComplaintRepository.Find("complaint-2")?.Status);
    }

    [Fact]
    public async Task AdminDashboard_IsAdminOnlyAndReturnsStatusTotals()
    {
        using var factory = new ApiTestFactory();
        using var client = factory.CreateClient();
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
        factory.ComplaintRepository.Add(CreateComplaint(
            "submitted",
            "CCM-SUB",
            "citizen-1",
            "sanitation",
            ComplaintStatuses.Submitted));
        factory.ComplaintRepository.Add(CreateComplaint(
            "progress",
            "CCM-PROG",
            "citizen-1",
            "water",
            ComplaintStatuses.InProgress));
        factory.ComplaintRepository.Add(CreateComplaint(
            "resolved",
            "CCM-RES",
            "citizen-2",
            "roads",
            ComplaintStatuses.Resolved));

        using var adminResponse = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/admin/dashboard",
            adminToken));
        using var citizenResponse = await client.SendAsync(AuthorizedRequest(
            HttpMethod.Get,
            "/api/admin/dashboard",
            citizenToken));

        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, citizenResponse.StatusCode);
        var dashboard = await adminResponse.Content.ReadFromJsonAsync<ComplaintDashboardDto>();
        Assert.NotNull(dashboard);
        Assert.Equal(3, dashboard.Total);
        Assert.Equal(1, dashboard.Submitted);
        Assert.Equal(1, dashboard.InProgress);
        Assert.Equal(1, dashboard.Resolved);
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

    private static Task<HttpResponseMessage> SendAssignAsync(
        HttpClient client,
        string token,
        string complaintId,
        string staffId)
    {
        var request = AuthorizedRequest(
            HttpMethod.Patch,
            $"/api/complaints/{complaintId}/assign",
            token);
        request.Content = JsonContent.Create(new AssignComplaintRequest
        {
            StaffId = staffId
        });
        return client.SendAsync(request);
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
            FullName = "Test Staff",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = "not-used",
            Role = role,
            DepartmentId = departmentId
        };
        Assert.True(await factory.AuthRepository.CreateAsync(user));
        return user;
    }

    private static Complaint CreateComplaint(
        string id,
        string ticketNumber,
        string citizenId,
        string departmentId,
        string status = ComplaintStatuses.Submitted) =>
        new()
        {
            Id = id,
            TicketNumber = ticketNumber,
            CitizenId = citizenId,
            Title = "Complaint " + id,
            Description = "Description " + id,
            Category = "Garbage",
            Priority = "Medium",
            Status = status,
            DepartmentId = departmentId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

    private static ComplaintLocationDto ValidLocation() => new()
    {
        Address = "1 Main Street",
        City = "Springfield",
        State = "CA",
        PostalCode = "90210",
        Latitude = 34.0,
        Longitude = -118.0
    };
}
