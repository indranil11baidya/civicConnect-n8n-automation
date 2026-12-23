using CivicComplaint.Domain.ValueObjects;

namespace CivicComplaint.Domain.Entities;

public class Complaint
{
    public string Id { get; set; } = string.Empty;
    public string TicketNumber { get; set; } = string.Empty;
    public string CitizenId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public ComplaintLocation Location { get; set; } = new();

    public string? DepartmentId { get; set; }
    public string? AssignedStaffId { get; set; }

    public AiClassification? AiClassification { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? SlaDueAt { get; set; }
}