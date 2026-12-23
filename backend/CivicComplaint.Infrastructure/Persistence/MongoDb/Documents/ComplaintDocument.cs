using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;

public class ComplaintDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("ticketNumber")]
    public string TicketNumber { get; set; } = string.Empty;

    [BsonElement("citizenId")]
    public string CitizenId { get; set; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    [BsonElement("category")]
    public string Category { get; set; } = string.Empty;

    [BsonElement("priority")]
    public string Priority { get; set; } = string.Empty;

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("location")]
    public ComplaintLocationDocument Location { get; set; } = new();

    [BsonElement("departmentId")]
    public string? DepartmentId { get; set; }

    [BsonElement("assignedStaffId")]
    public string? AssignedStaffId { get; set; }

    [BsonElement("aiClassification")]
    public AiClassificationDocument? AiClassification { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [BsonElement("slaDueAt")]
    public DateTime? SlaDueAt { get; set; }
}

public class ComplaintLocationDocument
{
    [BsonElement("address")]
    public string Address { get; set; } = string.Empty;

    [BsonElement("city")]
    public string City { get; set; } = string.Empty;

    [BsonElement("state")]
    public string State { get; set; } = string.Empty;

    [BsonElement("postalCode")]
    public string PostalCode { get; set; } = string.Empty;

    [BsonElement("latitude")]
    public double Latitude { get; set; }

    [BsonElement("longitude")]
    public double Longitude { get; set; }
}


public class AiClassificationDocument
{
    [BsonElement("provider")]
    public string Provider { get; set; } = string.Empty;

    [BsonElement("confidence")]
    public double Confidence { get; set; }

    [BsonElement("requiresReview")]
    public bool RequiresReview { get; set; }

    [BsonElement("suggestedCategory")]
    public string? SuggestedCategory { get; set; }

    [BsonElement("suggestedPriority")]
    public string? SuggestedPriority { get; set; }

    [BsonElement("suggestedDepartmentCode")]
    public string? SuggestedDepartmentCode { get; set; }
}
