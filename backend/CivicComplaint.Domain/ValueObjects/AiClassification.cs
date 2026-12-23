namespace CivicComplaint.Domain.ValueObjects;

public class AiClassification
{
    public string Provider { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public bool RequiresReview { get; set; }
}