using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Entities;
using CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;
using MongoDB.Driver;

namespace CivicComplaint.Infrastructure.Persistence.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly IMongoCollection<DepartmentDocument> _departments;

    public DepartmentRepository(IMongoDatabase database)
    {
        _departments = database.GetCollection<DepartmentDocument>(
            "departments");
    }

    public async Task<Department?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<DepartmentDocument>.Filter.And(
            Builders<DepartmentDocument>.Filter.Eq(
                department => department.Code, code),
            Builders<DepartmentDocument>.Filter.Eq(
                department => department.IsActive, true));

        var document = await _departments
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? null
            : DepartmentDocumentMapper.ToDomain(document);
    }

    public async Task<IReadOnlyList<Department>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<DepartmentDocument>.Filter.Eq(
            department => department.IsActive, true);

        var documents = await _departments
            .Find(filter)
            .ToListAsync(cancellationToken);

        return documents
            .Select(DepartmentDocumentMapper.ToDomain)
            .ToList();
    }
}