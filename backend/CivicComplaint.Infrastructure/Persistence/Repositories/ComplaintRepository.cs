
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Entities;
using CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;
using MongoDB.Driver;

namespace CivicComplaint.Infrastructure.Persistence.Repositories;

public class ComplaintRepository : IComplaintRepository
{
    private readonly IMongoCollection<ComplaintDocument> _complaints;

    public ComplaintRepository(IMongoDatabase database)
    {
        _complaints = database.GetCollection<ComplaintDocument>("complaints");
    }

    public async Task<Complaint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var document = await _complaints
            .Find(complaint => complaint.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? null
            : ComplaintDocumentMapper.ToDomain(document);
    }

    public async Task<Complaint?> GetByTicketNumberAsync(
        string ticketNumber,
        CancellationToken cancellationToken = default)
    {
        var document = await _complaints
            .Find(complaint => complaint.TicketNumber == ticketNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? null
            : ComplaintDocumentMapper.ToDomain(document);
    }

    public async Task<IReadOnlyList<Complaint>> GetByCitizenIdAsync(
        string citizenId,
        CancellationToken cancellationToken = default)
    {
        var documents = await _complaints
            .Find(complaint => complaint.CitizenId == citizenId)
            .SortByDescending(complaint => complaint.CreatedAt)
            .ToListAsync(cancellationToken);
        return documents.Select(ComplaintDocumentMapper.ToDomain).ToList();
    }

    public async Task<(long Total, long Submitted, long InProgress, long Resolved)>
        GetStatusCountsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await _complaints.Aggregate()
            .Group(
                complaint => complaint.Status,
                group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return (
            counts.Sum(item => item.Count),
            counts.Where(item => item.Status == "Submitted").Sum(item => item.Count),
            counts.Where(item => item.Status == "In Progress").Sum(item => item.Count),
            counts.Where(item => item.Status == "Resolved").Sum(item => item.Count));
    }

    public async Task<long> UnassignStaffAsync(
        string staffId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<ComplaintDocument>.Filter.Eq(
            complaint => complaint.AssignedStaffId,
            staffId);
        var update = Builders<ComplaintDocument>.Update
            .Set(complaint => complaint.AssignedStaffId, (string?)null)
            .Set(complaint => complaint.UpdatedAt, DateTime.UtcNow);
        var result = await _complaints.UpdateManyAsync(
            filter,
            update,
            cancellationToken: cancellationToken);
        return result.ModifiedCount;
    }

    public async Task<IReadOnlyList<Complaint>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var documents = await _complaints
            .Find(FilterDefinition<ComplaintDocument>.Empty)
            .SortByDescending(complaint => complaint.CreatedAt)
            .ToListAsync(cancellationToken);

        return documents
            .Select(ComplaintDocumentMapper.ToDomain)
            .ToList();
    }

    public async Task<(IReadOnlyList<Complaint> Items, long TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? priority,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        // Build MongoDB filters dynamically.
        var filterBuilder = Builders<ComplaintDocument>.Filter;

        var filters = new List<FilterDefinition<ComplaintDocument>>();

        if (!string.IsNullOrWhiteSpace(status))
        {
            filters.Add(filterBuilder.Eq(
                complaint => complaint.Status, status));
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            filters.Add(filterBuilder.Eq(
                complaint => complaint.Priority, priority));
        }

        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            filters.Add(filterBuilder.Eq(
                complaint => complaint.DepartmentId, departmentId));
        }

        var combinedFilter = filters.Count > 0
            ? filterBuilder.And(filters)
            : filterBuilder.Empty;

        // Count all records matching the filters.
        var totalCount = await _complaints.CountDocumentsAsync(
            combinedFilter,
            cancellationToken: cancellationToken);

        // Calculate how many records to skip.
        var skip = (page - 1) * pageSize;

        // Retrieve only the requested page.
        var documents = await _complaints
            .Find(combinedFilter)
            .SortByDescending(complaint => complaint.CreatedAt)
            .Skip(skip)
            .Limit(pageSize)
            .ToListAsync(cancellationToken);

        var items = documents
            .Select(ComplaintDocumentMapper.ToDomain)
            .ToList();

        return (items, totalCount);
    }

    public async Task CreateAsync(
    Complaint complaint,
    CancellationToken cancellationToken = default)
    {
        var document = ComplaintDocumentMapper.ToDocument(complaint);

        await _complaints.InsertOneAsync(
            document,
            cancellationToken: cancellationToken);
    }


    public async Task<bool> UpdateAsync(
        Complaint complaint,
        CancellationToken cancellationToken = default)
    {
        var document = ComplaintDocumentMapper.ToDocument(complaint);

        var result = await _complaints.ReplaceOneAsync(
            existing => existing.Id == complaint.Id,
            document,
            new ReplaceOptions { IsUpsert = false },
            cancellationToken);

        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var result = await _complaints.DeleteOneAsync(
            complaint => complaint.Id == id,
            cancellationToken);

        return result.DeletedCount > 0;
    }

    public async Task<IReadOnlyList<Complaint>> GetOverdueAsync(
    DateTime utcNow,
    CancellationToken cancellationToken = default)
    {
        var filterBuilder = Builders<ComplaintDocument>.Filter;

        var filter = filterBuilder.And(
            filterBuilder.Lt(
                complaint => complaint.SlaDueAt,
                (DateTime?)utcNow),

            filterBuilder.In(
                complaint => complaint.Status,
                new[]
                {
                "Submitted",
                "In Progress"
                })
        );

        var documents = await _complaints
            .Find(filter)
            .SortBy(complaint => complaint.SlaDueAt)
            .ToListAsync(cancellationToken);

        return documents
            .Select(ComplaintDocumentMapper.ToDomain)
            .ToList();
    }
}
