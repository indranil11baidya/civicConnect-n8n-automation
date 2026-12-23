
namespace CivicComplaint.Application.DTOs.Complaints;

public class CreateComplaintRequest
{
    public string CitizenId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Priority { get; set; } = "Medium";

    public ComplaintLocationDto Location { get; set; } = new();
}
