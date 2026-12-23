namespace CivicComplaint.Application.DTOs.Complaints;

/// <summary>Changes the workflow status of an existing complaint.</summary>
public sealed record UpdateComplaintStatusRequest
{
    public string Status { get; init; } = string.Empty;
}
