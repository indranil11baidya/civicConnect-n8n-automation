namespace CivicComplaint.Application.DTOs.Complaints;

/// <summary>Fields to update on an existing complaint.</summary>
public sealed record PatchComplaintRequest
{
    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Category { get; init; }

    public string? Priority { get; init; }

    public PatchComplaintLocationRequest? Location { get; init; }
}

/// <summary>Location fields to update on an existing complaint.</summary>
public sealed record PatchComplaintLocationRequest
{
    public string? Address { get; init; }

    public string? City { get; init; }

    public string? State { get; init; }

    public string? PostalCode { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }
}
