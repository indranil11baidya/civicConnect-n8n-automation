
using System.ComponentModel.DataAnnotations;

namespace CivicComplaint.Application.Features.Complaints.Options;

public sealed class AiClassificationOptions
{
    public const string SectionName = "AiClassification";

    [Range(0.0, 1.0)]
    public double ConfidenceThreshold { get; set; } = 0.80;
}
