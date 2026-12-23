
namespace CivicComplaint.Application.Features.Complaints.Services;

public class SlaCalculationService
{
    public DateTime CalculateDueDate(
        string priority,
        DateTime createdAt)
    {
        var slaDuration = priority.ToUpperInvariant() switch
        {
            "HIGH" => TimeSpan.FromHours(24),
            "MEDIUM" => TimeSpan.FromHours(72),
            "LOW" => TimeSpan.FromDays(7),

            _ => throw new ArgumentException(
                "Invalid complaint priority.",
                nameof(priority))
        };

        return createdAt.Add(slaDuration);
    }
}
