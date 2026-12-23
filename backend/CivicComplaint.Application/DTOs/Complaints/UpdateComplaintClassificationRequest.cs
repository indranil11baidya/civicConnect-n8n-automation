namespace CivicComplaint.Application.DTOs.Complaints;

public sealed record UpdateComplaintClassificationRequest
{
    public string? Category { get; init; }

    public string? Priority { get; init; }

    // AI metadata
    public string? Provider { get; init; }

    public double? Confidence { get; init; }

    public string? SuggestedDepartmentCode { get; init; }
}