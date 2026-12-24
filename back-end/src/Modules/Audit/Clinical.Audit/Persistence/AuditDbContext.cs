using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Audit.Persistence;

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "audit";

    public DbSet<AccessDeniedEvent> AccessDeniedEvents => Set<AccessDeniedEvent>();

    public DbSet<PatientChangedEvent> PatientChangedEvents => Set<PatientChangedEvent>();

    public DbSet<ClinicalAccessEvent> ClinicalAccessEvents => Set<ClinicalAccessEvent>();

    public DbSet<PlatformAccessEvent> PlatformAccessEvents => Set<PlatformAccessEvent>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PatientChangedEvent>(entity =>
        {
            entity.ToTable("patient_changed_events");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Action).HasMaxLength(40).IsRequired();
            entity.Property(row => row.ChangedFields).HasMaxLength(300).IsRequired();
            entity.HasIndex(row => new { row.TenantId, row.PatientId, row.OccurredAt });
        });

        modelBuilder.Entity<ClinicalAccessEvent>(entity =>
        {
            entity.ToTable("clinical_access_events");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Resource).HasMaxLength(40).IsRequired();
            entity.Property(row => row.Action).HasMaxLength(20).IsRequired();
            entity.HasIndex(row => new { row.TenantId, row.PatientId, row.OccurredAt });
        });

        modelBuilder.Entity<PlatformAccessEvent>(entity =>
        {
            entity.ToTable("platform_access_events");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Action).HasMaxLength(320).IsRequired();
            entity.Property(row => row.Reason).HasMaxLength(500);
            entity.Property(row => row.Method).HasMaxLength(10).IsRequired();
            entity.Property(row => row.Route).HasMaxLength(300).IsRequired();
            entity.Property(row => row.TraceId).HasMaxLength(64);
            entity.Property(row => row.Result).HasMaxLength(10).IsRequired();
            entity.HasIndex(row => row.OccurredAt);
            entity.HasIndex(row => new { row.TargetTenantId, row.OccurredAt });
        });

        modelBuilder.Entity<AccessDeniedEvent>(entity =>
        {
            entity.ToTable("access_denied_events");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Permission).HasMaxLength(100).IsRequired();
            entity.Property(row => row.Method).HasMaxLength(10).IsRequired();
            entity.Property(row => row.Route).HasMaxLength(300).IsRequired();
            entity.Property(row => row.TraceId).HasMaxLength(64);
            entity.Property(row => row.Resource).HasMaxLength(40);
            entity.Property(row => row.Action).HasMaxLength(20);
            entity.Property(row => row.ClientIp).HasMaxLength(45);
            entity.Property(row => row.UserAgent).HasMaxLength(256);
            entity.HasIndex(row => new { row.TenantId, row.OccurredAt });
        });
    }
}
