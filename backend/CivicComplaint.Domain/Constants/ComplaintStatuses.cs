namespace CivicComplaint.Domain.Constants;

public static class ComplaintStatuses
{
    public const string Submitted = "Submitted";
    public const string InProgress = "In Progress";
    public const string Resolved = "Resolved";

    public static readonly string[] All =
    [
        Submitted,
        InProgress,
        Resolved
    ];
}
