namespace InventoryManagement.Domain.Common;

/// <summary>Base for every persisted entity. Uses time-ordered GUIDs and UTC audit columns.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>Marker for organisation-owned (tenant) data.</summary>
public interface ITenantEntity
{
    Guid OrganisationId { get; set; }
}

public abstract class TenantEntity : BaseEntity, ITenantEntity
{
    public Guid OrganisationId { get; set; }
}

/// <summary>Entities that are deactivated / soft-deleted instead of physically removed.</summary>
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}

/// <summary>Tenant entity with soft delete + active flag (master data).</summary>
public abstract class MasterEntity : TenantEntity, ISoftDelete
{
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
