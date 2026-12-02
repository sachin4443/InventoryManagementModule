using InventoryManagement.Domain.Common;
using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Domain.Entities;

/// <summary>Key/value platform settings (installation flag, app name, platform SMTP...).</summary>
public class SystemSetting : BaseEntity
{
    public string Key { get; set; } = "";
    public string? Value { get; set; }
    public bool IsEncrypted { get; set; }
}

public class BusinessType : BaseEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public class InventoryLevel : BaseEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>1 = Basic, 2 = Complete, 3 = Advanced ERP. Higher levels include lower ones.</summary>
    public int Rank { get; set; }
}

/// <summary>Catalogue of every module / menu node / permission resource in the platform.</summary>
public class ModuleDefinition : BaseEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Group { get; set; } = "";
    public string? ParentCode { get; set; }
    public string? Route { get; set; }
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public string? Description { get; set; }
    /// <summary>Supported permission actions for this module.</summary>
    public PermissionAction SupportedActions { get; set; } = PermissionAction.All;
    /// <summary>Core modules are always enabled (dashboard, settings...).</summary>
    public bool IsCore { get; set; }
    public bool IsMenu { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public class ModuleTemplate : BaseEntity
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public Guid BusinessTypeId { get; set; }
    public BusinessType? BusinessType { get; set; }
    public Guid InventoryLevelId { get; set; }
    public InventoryLevel? InventoryLevel { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>JSON array of default role definitions: [{name, code, modules:{code:actions}}].</summary>
    public string? DefaultRolesJson { get; set; }
    public List<ModuleTemplateItem> Items { get; set; } = new();
}

public class ModuleTemplateItem : BaseEntity
{
    public Guid ModuleTemplateId { get; set; }
    public string ModuleCode { get; set; } = "";
    public string? CustomLabel { get; set; }
    public string? ParentCode { get; set; }
    public int SortOrder { get; set; }
    public PermissionAction AllowedActions { get; set; } = PermissionAction.All;
}

public class Organisation : BaseEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public Guid BusinessTypeId { get; set; }
    public BusinessType? BusinessType { get; set; }
    public Guid InventoryLevelId { get; set; }
    public InventoryLevel? InventoryLevel { get; set; }
    public Guid? ModuleTemplateId { get; set; }
    public string? CustomBusinessCategory { get; set; }
    public string? Gstin { get; set; }
    public string? Pan { get; set; }
    public string? Cin { get; set; }
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string? ContactPerson { get; set; }
    public string? Website { get; set; }
    public string? Address { get; set; }
    public string? Country { get; set; }
    public string? State { get; set; }
    public string? City { get; set; }
    public string? PinCode { get; set; }
    public string Currency { get; set; } = "INR";
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public int FinancialYearStartMonth { get; set; } = 4;
    public OrganisationStatus Status { get; set; } = OrganisationStatus.Active;
    public string? SuspensionReason { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Branding
    public string? LogoUrl { get; set; }
    public string? FaviconUrl { get; set; }
    public string PrimaryColor { get; set; } = "#2563eb";
    public string SecondaryColor { get; set; } = "#64748b";
    public string? SidebarColor { get; set; }
    public string? HeaderColor { get; set; }
    public string? ButtonColor { get; set; }
    public string DefaultTheme { get; set; } = "light";
    public string? LoginBannerText { get; set; }
    /// <summary>Root admin can lock branding so organisation admins cannot change it.</summary>
    public bool AllowCustomBranding { get; set; } = true;

    public OrganisationSettings? Settings { get; set; }
}

/// <summary>Per-organisation operational and communication settings (one-to-one).</summary>
public class OrganisationSettings : TenantEntity
{
    public string DateFormat { get; set; } = "dd-MM-yyyy";
    public string NumberFormat { get; set; } = "en-IN";
    public bool AllowNegativeStock { get; set; }
    public ValuationMethod ValuationMethod { get; set; } = ValuationMethod.WeightedAverage;
    public bool ReadOnlyOnExpiry { get; set; } = true;
    public bool AutoPostGrn { get; set; } = true;
    public string DocumentPrefixesJson { get; set; } = "{}";
    public int LowStockAlertHour { get; set; } = 9;
    public int ExpiryAlertDays { get; set; } = 30;

    // Communication (secrets stored encrypted)
    public string? SmtpHost { get; set; }
    public int? SmtpPort { get; set; }
    public string? SmtpUsername { get; set; }
    public string? SmtpPasswordEncrypted { get; set; }
    public string? FromEmail { get; set; }
    public string? FromName { get; set; }
    public bool SmtpUseSsl { get; set; } = true;
    public string? SmsProvider { get; set; }
    public string? SmsApiUrl { get; set; }
    public string? SmsApiKeyEncrypted { get; set; }
    public string? SmsSenderId { get; set; }
    public bool WhatsAppEnabled { get; set; }
    public string? SupportEmail { get; set; }
    public string? SupportPhone { get; set; }
}

public class OrganisationModule : TenantEntity
{
    public string ModuleCode { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public string? CustomLabel { get; set; }
    public string? ParentCode { get; set; }
    public int SortOrder { get; set; }
    public PermissionAction AllowedActions { get; set; } = PermissionAction.All;
}

public class OrganisationConfigurationSnapshot : TenantEntity
{
    public string Reason { get; set; } = "";
    public string SnapshotJson { get; set; } = "{}";
}

public class SubscriptionPlan : BaseEntity
{
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "INR";
    public BillingType BillingType { get; set; } = BillingType.Monthly;
    /// <summary>Duration in days for custom plans (other billing types derive duration).</summary>
    public int? DurationDays { get; set; }
    public int MaxUsers { get; set; } = 5;
    public int MaxBranches { get; set; } = 1;
    public int MaxWarehouses { get; set; } = 1;
    public int MaxProducts { get; set; } = 500;
    public int StorageLimitMb { get; set; } = 512;
    /// <summary>JSON array of enabled module codes; empty array = all modules allowed by organisation configuration.</summary>
    public string EnabledModulesJson { get; set; } = "[]";
    public string EnabledFeaturesJson { get; set; } = "[]";
    /// <summary>Named-user seats per licence product, e.g. {"FINANCE":2}. Products not listed are not seat-limited.</summary>
    public string ProductSeatsJson { get; set; } = "{}";
    public string SupportLevel { get; set; } = "Email";
    public int TrialDays { get; set; }
    public int GraceDays { get; set; } = 7;
    public bool AutoRenew { get; set; }
    public string? RenewalRules { get; set; }
    public bool IsFree { get; set; }
    public bool IsLifetime { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
}

public class OrganisationSubscription : TenantEntity
{
    public Guid PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }
    public DateTime StartDate { get; set; }
    /// <summary>Null for free / lifetime subscriptions (never expire).</summary>
    public DateTime? EndDate { get; set; }
    public int GraceDays { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public bool IsCurrent { get; set; } = true;
    public Guid? LicenceKeyId { get; set; }
    public int MaxUsers { get; set; }
    public int MaxBranches { get; set; }
    public int MaxWarehouses { get; set; }
    public int MaxProducts { get; set; }
    public string ProductSeatsJson { get; set; } = "{}";
    public string? Notes { get; set; }
}

public class LicenceKey : BaseEntity
{
    public string LicenceNumber { get; set; } = "";
    public Guid OrganisationId { get; set; }
    public Organisation? Organisation { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int AllowedUsers { get; set; }
    public int AllowedBranches { get; set; }
    public int AllowedWarehouses { get; set; }
    public string AllowedModulesJson { get; set; } = "[]";
    public string ProductSeatsJson { get; set; } = "{}";
    public LicenceStatus Status { get; set; } = LicenceStatus.Generated;
    /// <summary>Signed token (payload.signature, ECDSA P-256 / SHA-256).</summary>
    public string Token { get; set; } = "";
    public string TokenHash { get; set; } = "";
    public string? GeneratedByName { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public Guid? ActivatedBy { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
    public Guid? ReissuedFromId { get; set; }
    public string? Notes { get; set; }
}

public class LicenceActivation : BaseEntity
{
    public Guid? LicenceKeyId { get; set; }
    public Guid OrganisationId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string? IpAddress { get; set; }
    public string Mode { get; set; } = "online";
}

public class Payment : BaseEntity
{
    public Guid OrganisationId { get; set; }
    public Organisation? Organisation { get; set; }
    public Guid? PlanId { get; set; }
    public Guid? LicenceKeyId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string Method { get; set; } = "BankTransfer";
    public string? Reference { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;
    public string? Notes { get; set; }
}

public class AuditLog : BaseEntity
{
    public Guid? OrganisationId { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string? EntityId { get; set; }
    public string? Changes { get; set; }
    public string? IpAddress { get; set; }
    /// <summary>True when a platform administrator accessed organisation business data.</summary>
    public bool IsPrivilegedAccess { get; set; }
}

public class BackupRecord : BaseEntity
{
    public Guid? OrganisationId { get; set; }
    public BackupType Type { get; set; }
    public string FileName { get; set; } = "";
    public string StoragePath { get; set; } = "";
    public long SizeBytes { get; set; }
    public string? Checksum { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Queued;
    public string? Error { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool? VerificationPassed { get; set; }
    public string? Notes { get; set; }
}
