using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Catalog.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "catalog";

    public DbSet<Service> Services => Set<Service>();

    public DbSet<ServiceClinician> ServiceClinicians => Set<ServiceClinician>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Service>(service =>
        {
            service.ToTable("services");
            service.HasKey(entity => entity.Id);
            service.Property(entity => entity.Name).HasMaxLength(120).IsRequired();
            service.Property(entity => entity.NameKey).HasMaxLength(120).IsRequired();
            service.HasIndex(entity => new { entity.TenantId, entity.NameKey }).IsUnique();
            service.ToTable(table => table.HasCheckConstraint("ck_services_duration", "duration_minutes BETWEEN 5 AND 480"));
            service.ToTable(table => table.HasCheckConstraint("ck_services_price", "price >= 0"));
        });

        modelBuilder.Entity<ServiceClinician>(link =>
        {
            link.ToTable("service_clinicians");
            link.HasKey(entity => entity.Id);
            link.HasOne<Service>().WithMany().HasForeignKey(entity => entity.ServiceId).OnDelete(DeleteBehavior.Cascade);
            link.HasIndex(entity => new { entity.ServiceId, entity.UnitId, entity.ClinicianUserId }).IsUnique();
            link.HasIndex(entity => new { entity.TenantId, entity.UnitId, entity.ClinicianUserId });
        });
    }
}
