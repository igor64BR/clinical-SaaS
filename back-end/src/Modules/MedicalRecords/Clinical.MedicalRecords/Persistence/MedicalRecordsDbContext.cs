using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.MedicalRecords.Persistence;

public sealed class MedicalRecordsDbContext(DbContextOptions<MedicalRecordsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "medical_records";

    public const int MaxTextLength = 10_000;

    public const int MaxReasonLength = 300;

    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();

    public DbSet<AnamnesisVersion> AnamnesisVersions => Set<AnamnesisVersion>();

    public DbSet<Evolution> Evolutions => Set<Evolution>();

    public DbSet<Addendum> Addenda => Set<Addendum>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MedicalRecord>(record =>
        {
            record.ToTable("medical_records");
            record.HasKey(entity => entity.Id);
            record.HasIndex(entity => new { entity.TenantId, entity.PatientId }).IsUnique();
        });

        modelBuilder.Entity<AnamnesisVersion>(version =>
        {
            version.ToTable("anamnesis_versions");
            version.HasKey(entity => entity.Id);
            version.Property(entity => entity.TemplateSpecialty).HasMaxLength(40).IsRequired();
            version.Property(entity => entity.TemplateVersion).HasMaxLength(40).IsRequired();
            version.Property(entity => entity.Answers).HasColumnType("jsonb").IsRequired();
            version.Property(entity => entity.AlertNote).HasMaxLength(300);
            version.HasOne<MedicalRecord>().WithMany().HasForeignKey(entity => entity.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);
            version.HasIndex(entity => new { entity.MedicalRecordId, entity.Version }).IsUnique();
            version.ToTable(table => table.HasCheckConstraint("ck_anamnesis_versions_version", "version > 0"));
        });

        modelBuilder.Entity<Evolution>(evolution =>
        {
            evolution.ToTable("evolutions");
            evolution.HasKey(entity => entity.Id);
            evolution.Property(entity => entity.Text).HasMaxLength(MaxTextLength).IsRequired();
            evolution.Property(entity => entity.SpecialtyPayload).HasColumnType("jsonb");
            evolution.HasOne<MedicalRecord>().WithMany().HasForeignKey(entity => entity.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);
            evolution.HasIndex(entity => new { entity.TenantId, entity.MedicalRecordId, entity.CreatedAt });
        });

        modelBuilder.Entity<Addendum>(addendum =>
        {
            addendum.ToTable("addenda");
            addendum.HasKey(entity => entity.Id);
            addendum.Property(entity => entity.Reason).HasMaxLength(MaxReasonLength).IsRequired();
            addendum.Property(entity => entity.Text).HasMaxLength(MaxTextLength).IsRequired();
            addendum.HasOne<Evolution>().WithMany().HasForeignKey(entity => entity.EvolutionId).OnDelete(DeleteBehavior.Restrict);
            addendum.HasIndex(entity => new { entity.TenantId, entity.EvolutionId, entity.CreatedAt });
        });
    }
}
