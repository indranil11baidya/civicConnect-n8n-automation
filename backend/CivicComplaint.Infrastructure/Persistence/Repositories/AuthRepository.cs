using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Entities;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Infrastructure.Persistence.MongoDb.Documents;
using MongoDB.Driver;

namespace CivicComplaint.Infrastructure.Persistence.Repositories;

public sealed class AuthRepository : IAuthRepository
{
    private readonly IMongoCollection<UserAccountDocument> _users;
    private readonly IMongoCollection<AdminBootstrapClaimDocument> _bootstrapClaims;

    public AuthRepository(IMongoDatabase database)
    {
        _users = database.GetCollection<UserAccountDocument>("users");
        _bootstrapClaims = database.GetCollection<AdminBootstrapClaimDocument>(
            "adminBootstrapClaims");
    }

    public async Task<UserAccount?> GetByIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var document = await _users
            .Find(user => user.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? null : ToDomain(document);
    }

    public async Task<UserAccount?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        var document = await _users
            .Find(user => user.NormalizedEmail == normalizedEmail)
            .FirstOrDefaultAsync(cancellationToken);

        return document is null ? null : ToDomain(document);
    }

    public async Task<IReadOnlyList<UserAccount>> GetDepartmentStaffAsync(
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<UserAccountDocument>.Filter.Eq(
            user => user.Role,
            UserRoles.DepartmentStaff);
        if (!string.IsNullOrWhiteSpace(departmentId))
        {
            filter &= Builders<UserAccountDocument>.Filter.Eq(
                user => user.DepartmentId,
                departmentId);
        }

        var documents = await _users.Find(filter)
            .SortBy(user => user.FullName)
            .ToListAsync(cancellationToken);
        return documents.Select(ToDomain).ToList();
    }

    public async Task<IReadOnlyList<UserAccount>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<UserAccountDocument>.Filter.In(
            user => user.Role,
            [
                UserRoles.Admin,
                UserRoles.DepartmentStaff,
                UserRoles.AutomationService
            ]);
        var documents = await _users.Find(filter)
            .SortBy(user => user.FullName)
            .ToListAsync(cancellationToken);
        return documents.Select(ToDomain).ToList();
    }

    public async Task<bool> HasAnyAdminAsync(
        CancellationToken cancellationToken = default)
    {
        var count = await _users.CountDocumentsAsync(
            user => user.Role == UserRoles.Admin,
            cancellationToken: cancellationToken);
        return count > 0;
    }

    public async Task<bool> CreateFirstAdminAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _bootstrapClaims.InsertOneAsync(
                new AdminBootstrapClaimDocument(),
                cancellationToken: cancellationToken);
        }
        catch (MongoWriteException exception) when (
            exception.WriteError?.Code == 11000)
        {
            return false;
        }

        var created = await CreateAsync(user, cancellationToken);
        if (!created)
        {
            await _bootstrapClaims.DeleteOneAsync(
                claim => claim.Id == "first-admin",
                cancellationToken);
        }

        return created;
    }

    public async Task<bool> UpdateStaffAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        var update = Builders<UserAccountDocument>.Update
            .Set(account => account.FullName, user.FullName)
            .Set(account => account.DepartmentId, user.DepartmentId);
        var result = await _users.UpdateOneAsync(
            account => account.UserId == user.Id &&
                account.Role == UserRoles.DepartmentStaff,
            update,
            cancellationToken: cancellationToken);
        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteStaffAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var result = await _users.DeleteOneAsync(
            account => account.UserId == userId &&
                account.Role == UserRoles.DepartmentStaff,
            cancellationToken);
        return result.DeletedCount > 0;
    }

    public async Task<bool> CreateAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        var document = new UserAccountDocument
        {
            NormalizedEmail = user.NormalizedEmail,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PasswordHash = user.PasswordHash,
            Role = user.Role,
            DepartmentId = user.DepartmentId
        };

        try
        {
            await _users.InsertOneAsync(
                document,
                cancellationToken: cancellationToken);

            return true;
        }
        catch (MongoWriteException exception) when (
            exception.WriteError?.Code == 11000)
        {
            return false;
        }
    }

    private static UserAccount ToDomain(UserAccountDocument document) =>
        new()
        {
            Id = document.UserId,
            FullName = document.FullName,
            Email = document.Email,
            NormalizedEmail = document.NormalizedEmail,
            PasswordHash = document.PasswordHash,
            Role = document.Role,
            DepartmentId = document.DepartmentId
        };
}
