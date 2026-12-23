using MongoDB.Bson.Serialization.Attributes;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;

public sealed class AdminBootstrapClaimDocument
{
    [BsonId]
    public string Id { get; set; } = "first-admin";
}
