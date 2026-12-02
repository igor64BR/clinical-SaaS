using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Audit.Persistence;

public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "audit";

    public DbSet<AccessDeniedEvent> AccessDeniedEvents => Set<AccessDeniedEvent>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<AccessDeniedEvent>(entity =>
        {
            entity.ToTable("access_denied_events");
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Permission).HasMaxLength(100).IsRequired();
            entity.Property(row => row.Method).HasMaxLength(10).IsRequired();
            entity.Property(row => row.Route).HasMaxLength(300).IsRequired();
            entity.Property(row => row.TraceId).HasMaxLength(64);
            entity.HasIndex(row => new { row.TenantId, row.OccurredAt });
        });
}
