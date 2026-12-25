using Clinical.Patients.Privacy;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Patients.Persistence;

public sealed class PatientsDbContext(DbContextOptions<PatientsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "patients";

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<Guardianship> Guardianships => Set<Guardianship>();

    public DbSet<Consent> Consents => Set<Consent>();

    public DbSet<DataSubjectRequest> DataSubjectRequests => Set<DataSubjectRequest>();

    public DbSet<DataExport> DataExports => Set<DataExport>();

    public DbSet<PatientAccountLink> AccountLinks => Set<PatientAccountLink>();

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

        modelBuilder.Entity<Patient>().HasIndex(entity => new { entity.TenantId, entity.UserId }).IsUnique().HasFilter("user_id IS NOT NULL");

        modelBuilder.Entity<Consent>(consent =>
        {
            consent.ToTable("consents");
            consent.HasKey(entity => entity.Id);
            consent.Property(entity => entity.Document).HasMaxLength(20).IsRequired();
            consent.Property(entity => entity.Version).HasMaxLength(40).IsRequired();
            consent.Property(entity => entity.Purpose).HasMaxLength(60).IsRequired();
            consent.Property(entity => entity.LegalBasis).HasMaxLength(60).IsRequired();
            consent.Property(entity => entity.Channel).HasMaxLength(10).IsRequired();
            consent.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.PatientId).OnDelete(DeleteBehavior.Restrict);
            consent.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.Document, entity.AcceptedAt });
        });

        modelBuilder.Entity<DataSubjectRequest>(request =>
        {
            request.ToTable("data_subject_requests");
            request.HasKey(entity => entity.Id);
            request.Property(entity => entity.Type).HasMaxLength(20).IsRequired();
            request.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            request.Property(entity => entity.Details).HasMaxLength(2000);
            request.Property(entity => entity.Response).HasMaxLength(2000);
            request.Property(entity => entity.LegalBasis).HasMaxLength(300);
            request.Property(entity => entity.Version).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            request.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.PatientId).OnDelete(DeleteBehavior.Restrict);
            request.HasIndex(entity => new { entity.TenantId, entity.Status, entity.OpenedAt, entity.Id });
            request.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.OpenedAt });
            request.ToTable(table => table.HasCheckConstraint("ck_data_subject_requests_type", "type IN ('export', 'erasure', 'correction')"));
            request.ToTable(table => table.HasCheckConstraint("ck_data_subject_requests_status", "status IN ('open', 'done', 'rejected')"));
        });

        modelBuilder.Entity<DataExport>(export =>
        {
            export.ToTable("data_exports");
            export.HasKey(entity => entity.Id);
            export.Property(entity => entity.Payload).IsRequired();
            export.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.PatientId).OnDelete(DeleteBehavior.Restrict);
            export.HasOne<DataSubjectRequest>().WithMany().HasForeignKey(entity => entity.RequestId).OnDelete(DeleteBehavior.Restrict);
            export.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.CreatedAt });
            export.HasIndex(entity => entity.RequestId);
        });

        modelBuilder.Entity<PatientAccountLink>(link =>
        {
            link.ToTable("patient_account_links");
            link.HasKey(entity => entity.Id);
            link.Property(entity => entity.TokenHash).HasMaxLength(64);
            link.Property(entity => entity.Status).HasMaxLength(10).IsRequired();
            link.HasOne<Patient>().WithMany().HasForeignKey(entity => entity.PatientId).OnDelete(DeleteBehavior.Restrict);
            link.HasIndex(entity => new { entity.TenantId, entity.PatientId }).IsUnique();
            link.HasIndex(entity => entity.PatientId);
            link.HasIndex(entity => entity.TokenHash).IsUnique().HasFilter("token_hash IS NOT NULL");
            link.HasIndex(entity => new { entity.AccountId, entity.Status });
            link.ToTable(table => table.HasCheckConstraint("ck_patient_account_links_status", "status IN ('pending', 'active')"));
        });
    }
}
