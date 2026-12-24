
using System.Collections.Concurrent;
using System.Text;
using CivicComplaint.API.Services;
using CivicComplaint.Application.Interfaces;
using CivicComplaint.Domain.Constants;
using CivicComplaint.Domain.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace CivicComplaint.Tests;

internal sealed class ApiTestFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey =
        "integration-test-key-at-least-thirty-two-bytes";
    public const string TestBootstrapToken =
        "integration-test-bootstrap-token-at-least-thirty-two-bytes";
    private const string TestJwtIssuer = "CivicComplaint.Tests";
    private const string TestJwtAudience = "CivicComplaint.Tests";

    public InMemoryAuthRepository AuthRepository { get; } = new();
    public InMemoryComplaintRepository ComplaintRepository { get; } = new();
    public InMemoryDepartmentRepository DepartmentRepository { get; } = new();
    public string? BootstrapToken { get; set; } = TestBootstrapToken;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:Key", TestJwtKey);
        builder.UseSetting("Jwt:Issuer", TestJwtIssuer);
        builder.UseSetting("Jwt:Audience", TestJwtAudience);
        builder.UseSetting("MongoDb:ConnectionString", "mongodb://localhost:27017");
        builder.UseSetting("MongoDb:DatabaseName", "civicComplaintDB");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:Issuer"] = TestJwtIssuer,
                ["Jwt:Audience"] = TestJwtAudience,
                ["AdminBootstrap:Token"] = BootstrapToken,
                ["MongoDb:ConnectionString"] = "mongodb://localhost:27017",
                ["MongoDb:DatabaseName"] = "civicComplaintDB"
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtSettings>(settings =>
            {
                settings.Key = TestJwtKey;
                settings.Issuer = TestJwtIssuer;
                settings.Audience = TestJwtAudience;
            });

            services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options =>
                {
                    options.TokenValidationParameters.IssuerSigningKey =
                        new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(TestJwtKey));

                    options.TokenValidationParameters.ValidIssuer =
                        TestJwtIssuer;

                    options.TokenValidationParameters.ValidAudience =
                        TestJwtAudience;
                });

            services.RemoveAll<IAuthRepository>();
            services.AddSingleton<IAuthRepository>(AuthRepository);

            services.RemoveAll<IComplaintRepository>();
            services.AddSingleton<IComplaintRepository>(ComplaintRepository);

            services.RemoveAll<IDepartmentRepository>();
            services.AddSingleton<IDepartmentRepository>(DepartmentRepository);
        });
    }
}

internal sealed class InMemoryAuthRepository : IAuthRepository
{
    private readonly ConcurrentDictionary<string, UserAccount> _users =
        new(StringComparer.Ordinal);

    private readonly object _bootstrapLock = new();
    private bool _bootstrapClaimed;

    public Task<UserAccount?> GetByIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _users.Values.FirstOrDefault(user => user.Id == userId));
    }

    public Task<UserAccount?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        _users.TryGetValue(normalizedEmail, out var user);
        return Task.FromResult(user);
    }

    public Task<bool> CreateAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_users.TryAdd(user.NormalizedEmail, user));
    }

    public Task<IReadOnlyList<UserAccount>> GetDepartmentStaffAsync(
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<UserAccount> staff = _users.Values.Where(
            user => user.Role == UserRoles.DepartmentStaff);

        if (!string.IsNullOrWhiteSpace(departmentId))
            staff = staff.Where(user => user.DepartmentId == departmentId);

        return Task.FromResult<IReadOnlyList<UserAccount>>(staff.ToList());
    }

    public Task<IReadOnlyList<UserAccount>> GetManagedUsersAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<UserAccount>>(
            _users.Values
                .Where(user => user.Role is UserRoles.Admin
                    or UserRoles.DepartmentStaff
                    or UserRoles.AutomationService)
                .OrderBy(user => user.FullName)
                .ToList());
    }

    public Task<bool> HasAnyAdminAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(
            _users.Values.Any(user => user.Role == UserRoles.Admin));

    public Task<bool> CreateFirstAdminAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        lock (_bootstrapLock)
        {
            if (_bootstrapClaimed ||
                _users.Values.Any(existing => existing.Role == UserRoles.Admin))
            {
                return Task.FromResult(false);
            }

            _bootstrapClaimed = true;

            if (_users.TryAdd(user.NormalizedEmail, user))
            {
                return Task.FromResult(true);
            }

            _bootstrapClaimed = false;
            return Task.FromResult(false);
        }
    }

    public Task<bool> UpdateStaffAsync(
        UserAccount user,
        CancellationToken cancellationToken = default)
    {
        var existing = _users.Values.FirstOrDefault(
            account => account.Id == user.Id &&
                account.Role == UserRoles.DepartmentStaff);

        if (existing is null)
            return Task.FromResult(false);

        existing.FullName = user.FullName;
        existing.DepartmentId = user.DepartmentId;

        return Task.FromResult(true);
    }

    public Task<bool> DeleteStaffAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var existing = _users.Values.FirstOrDefault(
            account => account.Id == userId &&
                account.Role == UserRoles.DepartmentStaff);

        return Task.FromResult(
            existing is not null &&
                _users.TryRemove(existing.NormalizedEmail, out _));
    }
}

internal sealed class InMemoryComplaintRepository : IComplaintRepository
{
    private readonly ConcurrentDictionary<string, Complaint> _complaints = new();

    public void Add(Complaint complaint) =>
        _complaints[complaint.Id] = complaint;

    public Complaint? Find(string id) =>
        _complaints.TryGetValue(id, out var complaint) ? complaint : null;

    public Task<Complaint?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Find(id));
    }

    public Task<Complaint?> GetByTicketNumberAsync(
        string ticketNumber,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _complaints.Values.FirstOrDefault(
                complaint => complaint.TicketNumber == ticketNumber));
    }

    public Task<IReadOnlyList<Complaint>> GetByCitizenIdAsync(
        string citizenId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Complaint>>(
            _complaints.Values
                .Where(complaint => complaint.CitizenId == citizenId)
                .OrderByDescending(complaint => complaint.CreatedAt)
                .ToList());
    }

    public Task<(long Total, long Submitted, long InProgress, long Resolved)>
        GetStatusCountsAsync(CancellationToken cancellationToken = default)
    {
        var complaints = _complaints.Values.ToList();

        return Task.FromResult((
            (long)complaints.Count,
            complaints.LongCount(item =>
                item.Status == ComplaintStatuses.Submitted),
            complaints.LongCount(item =>
                item.Status == ComplaintStatuses.InProgress),
            complaints.LongCount(item =>
                item.Status == ComplaintStatuses.Resolved)));
    }

    public Task<long> UnassignStaffAsync(
        string staffId,
        CancellationToken cancellationToken = default)
    {
        var assigned = _complaints.Values
            .Where(complaint => complaint.AssignedStaffId == staffId)
            .ToList();

        foreach (var complaint in assigned)
        {
            complaint.AssignedStaffId = null;
            complaint.UpdatedAt = DateTime.UtcNow;
        }

        return Task.FromResult((long)assigned.Count);
    }

    public Task<IReadOnlyList<Complaint>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Complaint>>(
            _complaints.Values.ToList());
    }

    // Returns complaints whose SLA deadline has passed
    // and which are not yet resolved.
    public Task<IReadOnlyList<Complaint>> GetOverdueAsync(
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Complaint> overdue = _complaints.Values
            .Where(complaint =>
                complaint.SlaDueAt.HasValue &&
                complaint.SlaDueAt.Value < utcNow &&
                (complaint.Status == ComplaintStatuses.Submitted ||
                 complaint.Status == ComplaintStatuses.InProgress))
            .OrderBy(complaint => complaint.SlaDueAt)
            .ToList();

        return Task.FromResult(overdue);
    }

    public Task<(IReadOnlyList<Complaint> Items, long TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? status,
        string? priority,
        string? departmentId,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Complaint> matches = _complaints.Values;

        if (!string.IsNullOrWhiteSpace(status))
            matches = matches.Where(item => item.Status == status);

        if (!string.IsNullOrWhiteSpace(priority))
            matches = matches.Where(item => item.Priority == priority);

        if (!string.IsNullOrWhiteSpace(departmentId))
            matches = matches.Where(item => item.DepartmentId == departmentId);

        var result = matches.ToList();

        return Task.FromResult<(IReadOnlyList<Complaint>, long)>(
            (result.Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList(), result.Count));
    }

    public Task CreateAsync(
        Complaint complaint,
        CancellationToken cancellationToken = default)
    {
        _complaints[complaint.Id] = complaint;
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(
        Complaint complaint,
        CancellationToken cancellationToken = default)
    {
        if (!_complaints.ContainsKey(complaint.Id))
            return Task.FromResult(false);

        _complaints[complaint.Id] = complaint;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_complaints.TryRemove(id, out _));
    }
}

internal sealed class InMemoryDepartmentRepository : IDepartmentRepository
{
    private readonly ConcurrentDictionary<string, Department> _departments = new();

    public void Add(Department department) =>
        _departments[department.Id] = department;

    public Task<Department?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _departments.Values.FirstOrDefault(
                department => department.Code == code));
    }

    public Task<IReadOnlyList<Department>> GetAllActiveAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Department>>(
            _departments.Values
                .Where(department => department.IsActive)
                .ToList());
    }
}
