using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Domain.Entities;

/// <summary>Every login account: platform admins (no organisation) and organisation users.</summary>
public class User : BaseEntity
{
    public Guid? OrganisationId { get; set; }
    public Organisation? Organisation { get; set; }
    public UserType UserType { get; set; } = UserType.OrganisationUser;
    public string Username { get; set; } = "";
    public string NormalizedUsername { get; set; } = "";
    public string Email { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Mobile { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsOrganisationOwner { get; set; }
    public bool EmailConfirmed { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool MustChangePassword { get; set; }
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public string? ProfileImageUrl { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public bool IsDeleted { get; set; }
    public List<UserRole> UserRoles { get; set; } = new();
}

public class Role : TenantEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public int HierarchyLevel { get; set; } = 50;
    public List<RolePermission> Permissions { get; set; } = new();
}

public class UserRole : TenantEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public Guid RoleId { get; set; }
    public Role? Role { get; set; }
}

public class RolePermission : TenantEntity
{
    public Guid RoleId { get; set; }
    public string ModuleCode { get; set; } = "";
    public PermissionAction Actions { get; set; }
    public DataScope DataScope { get; set; } = DataScope.All;
}

/// <summary>User specific overrides: Allow adds actions, Deny removes them.</summary>
public class UserPermission : TenantEntity
{
    public Guid UserId { get; set; }
    public string ModuleCode { get; set; } = "";
    public PermissionAction Allow { get; set; }
    public PermissionAction Deny { get; set; }
    public DataScope? DataScope { get; set; }
}

/// <summary>When rows exist for a user, the user is restricted to those warehouses.</summary>
public class UserWarehouse : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid WarehouseId { get; set; }
}

public class Branch : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Gstin { get; set; }
    public bool IsHeadOffice { get; set; }
}

public class Department : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid? ParentId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ManagerEmployeeId { get; set; }
    public string? Description { get; set; }
}

public class Designation : MasterEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Description { get; set; }
}

public class EmployeeProfile : MasterEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public string EmployeeCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Guid? DesignationId { get; set; }
    public Designation? Designation { get; set; }
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    public Guid? ReportingManagerId { get; set; }
    public DateTime? JoiningDate { get; set; }
    public string? PhotoUrl { get; set; }
    public string? Address { get; set; }
}

/// <summary>Refresh tokens double as sessions (SessionId groups a rotation chain).</summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedByHash { get; set; }
    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }
    public DateTime LastUsedAt { get; set; } = DateTime.UtcNow;
}

public class LoginHistory : BaseEntity
{
    public Guid? UserId { get; set; }
    public Guid? OrganisationId { get; set; }
    public string Username { get; set; } = "";
    public bool Success { get; set; }
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string Purpose { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

public class UserPreference : BaseEntity
{
    public Guid UserId { get; set; }
    public string Theme { get; set; } = "light";
    public string? ThemeColor { get; set; }
    public bool SidebarCollapsed { get; set; }
    public string DashboardWidgetsJson { get; set; } = "[]";
    public string TableDensity { get; set; } = "normal";
    public string Language { get; set; } = "en";
    public string? DateFormat { get; set; }
    public string NotificationPrefsJson { get; set; } = "{\"inApp\":true,\"email\":true,\"sms\":false}";
}
