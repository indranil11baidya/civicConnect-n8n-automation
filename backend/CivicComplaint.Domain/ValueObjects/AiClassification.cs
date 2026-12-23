
namespace CivicComplaint.Domain.ValueObjects;

public class AiClassification
{
    // AI provider information
    public string Provider { get; set; } = string.Empty;

    // AI confidence score (0 to 1)
    public double Confidence { get; set; }

    // Whether human review is required
    public bool RequiresReview { get; set; }

    // AI-generated suggestions
    public string? SuggestedCategory { get; set; }

    public string? SuggestedPriority { get; set; }

    public string? SuggestedDepartmentCode { get; set; }
}
