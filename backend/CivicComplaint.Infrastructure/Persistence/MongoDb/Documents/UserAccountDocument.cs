using MongoDB.Bson.Serialization.Attributes;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;

public class UserAccountDocument
{
    [BsonId]
    public string NormalizedEmail { get; set; } = string.Empty;

    [BsonElement("userId")]
    public string UserId { get; set; } = string.Empty;

    [BsonElement("fullName")]
    public string FullName { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = string.Empty;

    [BsonElement("role")]
    public string Role { get; set; } = "Citizen";

    [BsonElement("departmentId")]
    public string? DepartmentId { get; set; }
}
