using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Organizations.Persistence;

public sealed class OrganizationsDbContext(DbContextOptions<OrganizationsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "organizations";

    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Unit> Units => Set<Unit>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(tenant =>
        {
            tenant.HasKey(entity => entity.Id);
            tenant.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Unit>(unit =>
        {
            unit.HasKey(entity => entity.Id);
            unit.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
            unit.Property(entity => entity.Cep).HasMaxLength(8).IsRequired();
            unit.Property(entity => entity.Street).HasMaxLength(200).IsRequired();
            unit.Property(entity => entity.Number).HasMaxLength(20).IsRequired();
            unit.Property(entity => entity.Complement).HasMaxLength(100);
            unit.Property(entity => entity.District).HasMaxLength(100).IsRequired();
            unit.Property(entity => entity.City).HasMaxLength(100).IsRequired();
            unit.Property(entity => entity.State).HasMaxLength(2).IsRequired();
            unit.Property(entity => entity.Phone).HasMaxLength(16);
            unit.Property(entity => entity.WhatsApp).HasMaxLength(16);
            unit.Property(entity => entity.TimeZone).HasMaxLength(64).IsRequired();
            unit.Property(entity => entity.Specialty).HasMaxLength(30).IsRequired();
            unit.HasOne<Tenant>().WithMany().HasForeignKey(entity => entity.TenantId).OnDelete(DeleteBehavior.Restrict);
            unit.HasIndex(entity => entity.TenantId);
        });
    }
}
