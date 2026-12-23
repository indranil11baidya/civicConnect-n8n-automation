namespace CivicComplaint.Application.DTOs.Complaints;

/// <summary>Fields used to update a complaint's category and priority.</summary>
public sealed record UpdateComplaintClassificationRequest
{
    public string? Category { get; init; }

    public string? Priority { get; init; }
}
