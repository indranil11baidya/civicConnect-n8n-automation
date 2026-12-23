using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CivicComplaint.Application.DTOs.Complaints;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Tests;

public sealed class ComplaintStatusApiTests
{
    private const string ComplaintId = "complaint-1";
    private const string ComplaintDepartmentId = "sanitation";

    [Fact]
    public async Task DepartmentStaff_CanUpdateStatusInOwnDepartment()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            ComplaintDepartmentId);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            "in progress");

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            string.Join(", ", response.Headers.WwwAuthenticate));
        var updated = factory.ComplaintRepository.Find(ComplaintId);
        Assert.NotNull(updated);
        Assert.Equal(ComplaintStatuses.InProgress, updated.Status);
        Assert.True(updated.UpdatedAt > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task DepartmentStaff_CannotUpdateComplaintInAnotherDepartment()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "water");

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            ComplaintStatuses.Resolved);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Submitted,
            factory.ComplaintRepository.Find(ComplaintId)?.Status);
    }

    [Fact]
    public async Task Admin_CanUpdateStatusAcrossDepartments()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            ComplaintStatuses.Resolved);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Resolved,
            factory.ComplaintRepository.Find(ComplaintId)?.Status);
    }

    [Fact]
    public async Task Citizen_CannotUpdateComplaintStatus()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            ComplaintStatuses.InProgress);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Submitted,
            factory.ComplaintRepository.Find(ComplaintId)?.Status);
    }

    [Fact]
    public async Task DepartmentStaff_WithoutDepartmentClaim_CannotUpdateStatus()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            null);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            ComplaintStatuses.InProgress);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StatusUpdate_WithInvalidStatus_ReturnsBadRequestWithoutMutation()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            ComplaintDepartmentId);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            ComplaintId,
            "Cancelled");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Submitted,
            factory.ComplaintRepository.Find(ComplaintId)?.Status);
    }

    [Fact]
    public async Task StatusUpdate_ForMissingComplaint_ReturnsNotFound()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendStatusUpdateAsync(
            client,
            token,
            "missing-complaint",
            ComplaintStatuses.Resolved);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task StatusUpdate_WithoutToken_ReturnsUnauthorized()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        using var response = await SendStatusUpdateAsync(
            client,
            null,
            ComplaintId,
            ComplaintStatuses.Resolved);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DepartmentStaff_CanUpdateClassificationInOwnDepartment()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            ComplaintDepartmentId);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest { Priority = "High" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = factory.ComplaintRepository.Find(ComplaintId);
        Assert.NotNull(updated);
        Assert.Equal("High", updated.Priority);
        Assert.True(updated.SlaDueAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Admin_CanChangeCategoryAndReassignDepartment()
    {
        using var factory = CreateFactoryWithComplaint();
        factory.DepartmentRepository.Add(new Department
        {
            Id = "water",
            Code = "WAT",
            Name = "Water",
            IsActive = true
        });
        var complaint = factory.ComplaintRepository.Find(ComplaintId)!;
        complaint.AssignedStaffId = "staff-1";
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest { Category = "Water" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Water", complaint.Category);
        Assert.Equal("water", complaint.DepartmentId);
        Assert.Null(complaint.AssignedStaffId);
    }

    [Fact]
    public async Task DepartmentStaff_CannotUpdateClassificationInAnotherDepartment()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "staff@example.com",
            UserRoles.DepartmentStaff,
            "water");

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest { Priority = "High" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            "Medium",
            factory.ComplaintRepository.Find(ComplaintId)?.Priority);
    }

    [Fact]
    public async Task Citizen_CannotUpdateComplaintClassification()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest { Category = "Water" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(
            "Garbage",
            factory.ComplaintRepository.Find(ComplaintId)?.Category);
    }

    [Fact]
    public async Task ClassificationUpdate_WithNoFields_ReturnsBadRequest()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "Medium",
            factory.ComplaintRepository.Find(ComplaintId)?.Priority);
    }

    [Fact]
    public async Task ClassificationUpdate_WithInvalidPriority_ReturnsBadRequest()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            ComplaintId,
            new UpdateComplaintClassificationRequest { Priority = "Urgent" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "Medium",
            factory.ComplaintRepository.Find(ComplaintId)?.Priority);
    }

    [Fact]
    public async Task ClassificationUpdate_ForMissingComplaint_ReturnsNotFound()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "admin@example.com",
            UserRoles.Admin,
            null);

        using var response = await SendClassificationUpdateAsync(
            client,
            token,
            "missing-complaint",
            new UpdateComplaintClassificationRequest { Priority = "High" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GeneralComplaintPatch_CannotChangeStatus()
    {
        using var factory = CreateFactoryWithComplaint();
        using var client = factory.CreateClient();
        var token = await AuthApiTests.CreateTokenForUserAsync(
            factory,
            "citizen@example.com",
            UserRoles.Citizen,
            null);
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/Complaints/{ComplaintId}")
        {
            Content = JsonContent.Create(new { status = ComplaintStatuses.Resolved })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ComplaintStatuses.Submitted,
            factory.ComplaintRepository.Find(ComplaintId)?.Status);
    }

    private static ApiTestFactory CreateFactoryWithComplaint()
    {
        var factory = new ApiTestFactory();
        factory.ComplaintRepository.Add(new Complaint
        {
            Id = ComplaintId,
            TicketNumber = "CCM-TEST-1",
            Title = "Test complaint",
            Description = "Complaint used by API integration tests",
            Category = "Garbage",
            Priority = "Medium",
            DepartmentId = ComplaintDepartmentId,
            Status = ComplaintStatuses.Submitted
        });
        return factory;
    }

    private static Task<HttpResponseMessage> SendStatusUpdateAsync(
        HttpClient client,
        string? token,
        string complaintId,
        string status)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/Complaints/{complaintId}/status")
        {
            Content = JsonContent.Create(new UpdateComplaintStatusRequest
            {
                Status = status
            })
        };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token);
        }

        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> SendClassificationUpdateAsync(
        HttpClient client,
        string? token,
        string complaintId,
        UpdateComplaintClassificationRequest update)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"/api/Complaints/{complaintId}/classification")
        {
            Content = JsonContent.Create(update)
        };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token);
        }

        return client.SendAsync(request);
    }
}
