using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Persistence;

public sealed class PatientsDbContext(DbContextOptions<PatientsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "patients";

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Guardianship> Guardianships => Set<Guardianship>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(patient =>
        {
            patient.ToTable("patients");
            patient.HasKey(entity => entity.Id);
            patient.Property(entity => entity.FullName).HasMaxLength(200).IsRequired();
            patient.Property(entity => entity.SocialName).HasMaxLength(200);
            patient.Property(entity => entity.SearchName).HasMaxLength(400).IsRequired();
            patient.Property(entity => entity.CpfCipher).IsRequired();
            patient.Property(entity => entity.CpfIndex).IsRequired();
            patient.Property(entity => entity.MobileCipher).IsRequired();
            patient.Property(entity => entity.MobileIndex).IsRequired();
            patient.Property(entity => entity.Email).HasMaxLength(254);
            patient.Property(entity => entity.Cep).HasMaxLength(8);
            patient.Property(entity => entity.Street).HasMaxLength(200);
            patient.Property(entity => entity.Number).HasMaxLength(20);
            patient.Property(entity => entity.Complement).HasMaxLength(100);
            patient.Property(entity => entity.District).HasMaxLength(100);
            patient.Property(entity => entity.City).HasMaxLength(100);
            patient.Property(entity => entity.State).HasMaxLength(2);
            patient.HasIndex(entity => new { entity.TenantId, entity.CpfIndex }).IsUnique();
            patient.HasIndex(entity => new { entity.TenantId, entity.MobileIndex });
            patient.Property(entity => entity.ActivityAt).HasComputedColumnSql("coalesce(updated_at, created_at)", stored: true);
            patient.HasIndex(entity => new { entity.TenantId, entity.ActivityAt, entity.Id }).IsDescending(false, true, true);
            patient.HasIndex(entity => entity.SearchName).HasMethod("gin").HasOperators("patients.gin_trgm_ops");
        });

        modelBuilder.Entity<Guardianship>(link =>
        {
            link.ToTable("guardianships");
            link.HasKey(entity => entity.Id);
            link.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            link.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.PatientId).OnDelete(DeleteBehavior.Restrict);
            link.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.GuardianPatientId).OnDelete(DeleteBehavior.Restrict);
            link.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.GuardianPatientId }).IsUnique();
            link.HasIndex(entity => entity.GuardianPatientId);
        });
    }
}
