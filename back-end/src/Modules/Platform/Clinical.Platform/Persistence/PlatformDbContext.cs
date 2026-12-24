using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Platform.Persistence;

/// <summary>Read-only context over the <c>platform.*_v</c> views. Connects as <c>clinical_platform</c>; never writes.</summary>
public sealed class PlatformDbContext(DbContextOptions<PlatformDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "platform";

    public DbSet<OrganizationRow> Organizations => Set<OrganizationRow>();

    public DbSet<AuditEventRow> AuditEvents => Set<AuditEventRow>();

    public DbSet<SupportUnitRow> SupportUnits => Set<SupportUnitRow>();

    public DbSet<SupportTeamRow> SupportTeam => Set<SupportTeamRow>();

    public DbSet<OverviewRow> Overview => Set<OverviewRow>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrganizationRow>().HasNoKey().ToTable("organizations_v", SchemaName, table => table.ExcludeFromMigrations());
        modelBuilder.Entity<AuditEventRow>().HasNoKey().ToTable("audit_events_v", SchemaName, table => table.ExcludeFromMigrations());
        modelBuilder.Entity<SupportUnitRow>().HasNoKey().ToTable("support_units_v", SchemaName, table => table.ExcludeFromMigrations());
        modelBuilder.Entity<SupportTeamRow>().HasNoKey().ToTable("support_team_v", SchemaName, table => table.ExcludeFromMigrations());
        modelBuilder.Entity<OverviewRow>().HasNoKey().ToTable("overview_v", SchemaName, table => table.ExcludeFromMigrations());
    }
}

public sealed class OrganizationRow
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string LegalName { get; set; } = string.Empty;

    public string? Cnpj { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset? SuspendedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int UnitCount { get; set; }

    public int UserCount { get; set; }
}

public sealed class AuditEventRow
{
    public Guid Id { get; set; }

    /// <summary><c>platform</c> (a call to /api/platform) or <c>denied</c> (a 403 anywhere).</summary>
    public string Kind { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }

    public Guid? TenantId { get; set; }

    public Guid? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public string Method { get; set; } = string.Empty;

    public string Route { get; set; } = string.Empty;

    public string Result { get; set; } = string.Empty;

    public string? TraceId { get; set; }
}

public sealed class SupportUnitRow
{
    public Guid TenantId { get; set; }

    public Guid UnitId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public sealed class SupportTeamRow
{
    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public Guid UnitId { get; set; }

    public string Role { get; set; } = string.Empty;
}

public sealed class OverviewRow
{
    public long ActiveOrganizations { get; set; }

    public long SuspendedOrganizations { get; set; }

    public long ActiveUsers { get; set; }

    public long AppointmentsMonth { get; set; }

    public long PaymentsMonth { get; set; }
}
