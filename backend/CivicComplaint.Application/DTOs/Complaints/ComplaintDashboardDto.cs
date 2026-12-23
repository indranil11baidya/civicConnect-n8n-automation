namespace CivicComplaint.Application.DTOs.Complaints;

/// <summary>Complaint totals grouped by workflow status.</summary>
public sealed record ComplaintDashboardDto(
    long Total,
    long Submitted,
    long InProgress,
    long Resolved);
