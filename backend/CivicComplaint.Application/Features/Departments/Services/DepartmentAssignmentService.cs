using CivicComplaint.Application.Interfaces;

namespace CivicComplaint.Application.Features.Departments.Services;

public class DepartmentAssignmentService
{
    private readonly IDepartmentRepository _departmentRepository;

    private static readonly Dictionary<string, string> CategoryDepartmentMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "Garbage", "SAN" },
            { "Water", "WAT" },
            { "Road", "RD" },
            { "Electricity", "ELE" },
            { "Drainage", "DRN" },
            { "Public Safety", "SAF" }
        };

    public DepartmentAssignmentService(
        IDepartmentRepository departmentRepository)
    {
        _departmentRepository = departmentRepository;
    }

    public async Task<string?> GetDepartmentIdAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        if (!CategoryDepartmentMap.TryGetValue(category, out var departmentCode))
        {
            return null;
        }

        var department = await _departmentRepository.GetByCodeAsync(
            departmentCode,
            cancellationToken);

        return department?.Id;
    }
}