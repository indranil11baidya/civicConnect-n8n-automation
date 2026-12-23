using CivicComplaint.Domain.Entities;

namespace CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;

public static class DepartmentDocumentMapper
{
    public static Department ToDomain(DepartmentDocument document)
    {
        return new Department
        {
            Id = document.Id,
            Name = document.Name,
            Code = document.Code,
            Description = document.Description,
            IsActive = document.IsActive,
            CreatedAt = document.CreatedAt
        };
    }

    public static DepartmentDocument ToDocument(Department department)
    {
        return new DepartmentDocument
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            Description = department.Description,
            IsActive = department.IsActive,
            CreatedAt = department.CreatedAt
        };
    }
}