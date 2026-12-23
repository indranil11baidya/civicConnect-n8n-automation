namespace CivicComplaint.Domain.Constants;

public static class UserRoles
{
    public const string Citizen = "Citizen";
    public const string DepartmentStaff = "DepartmentStaff";
    public const string Admin = "Admin";
    public const string DepartmentStaffOrAdmin = DepartmentStaff + "," + Admin;
    public const string AutomationService = "AutomationService";
}
