
using CivicComplaint.Domain.Entities;
using CivicComplaint.Domain.ValueObjects;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;

public static class ComplaintDocumentMapper
{
    public static Complaint ToDomain(ComplaintDocument document)
    {
        return new Complaint
        {
            Id = document.Id,
            TicketNumber = document.TicketNumber,
            CitizenId = document.CitizenId,
            Title = document.Title,
            Description = document.Description,
            Category = document.Category,
            Priority = document.Priority,
            Status = document.Status,

            Location = new ComplaintLocation
            {
                Address = document.Location.Address,
                City = document.Location.City,
                State = document.Location.State,
                PostalCode = document.Location.PostalCode,
                Latitude = document.Location.Latitude,
                Longitude = document.Location.Longitude
            },

            DepartmentId = document.DepartmentId,
            AssignedStaffId = document.AssignedStaffId,

            AiClassification = document.AiClassification is null
                ? null
                : new AiClassification
                {
                    Provider = document.AiClassification.Provider,
                    Confidence = document.AiClassification.Confidence,
                    RequiresReview = document.AiClassification.RequiresReview,
                    SuggestedCategory = document.AiClassification.SuggestedCategory,
                    SuggestedPriority = document.AiClassification.SuggestedPriority,
                    SuggestedDepartmentCode = document.AiClassification.SuggestedDepartmentCode
                },

            CreatedAt = document.CreatedAt,
            UpdatedAt = document.UpdatedAt,
            SlaDueAt = document.SlaDueAt
        };
    }

    public static ComplaintDocument ToDocument(Complaint complaint)
    {
        return new ComplaintDocument
        {
            Id = complaint.Id,
            TicketNumber = complaint.TicketNumber,
            CitizenId = complaint.CitizenId,
            Title = complaint.Title,
            Description = complaint.Description,
            Category = complaint.Category,
            Priority = complaint.Priority,
            Status = complaint.Status,

            Location = new ComplaintLocationDocument
            {
                Address = complaint.Location.Address,
                City = complaint.Location.City,
                State = complaint.Location.State,
                PostalCode = complaint.Location.PostalCode,
                Latitude = complaint.Location.Latitude,
                Longitude = complaint.Location.Longitude
            },

            DepartmentId = complaint.DepartmentId,
            AssignedStaffId = complaint.AssignedStaffId,

            AiClassification = complaint.AiClassification is null
                ? null
                : new AiClassificationDocument
                {
                    Provider = complaint.AiClassification.Provider,
                    Confidence = complaint.AiClassification.Confidence,
                    RequiresReview = complaint.AiClassification.RequiresReview,
                    SuggestedCategory = complaint.AiClassification.SuggestedCategory,
                    SuggestedPriority = complaint.AiClassification.SuggestedPriority,
                    SuggestedDepartmentCode = complaint.AiClassification.SuggestedDepartmentCode
                },

            CreatedAt = complaint.CreatedAt,
            UpdatedAt = complaint.UpdatedAt,
            SlaDueAt = complaint.SlaDueAt
        };
    }
}
