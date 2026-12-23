using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Dentistry.Persistence;

public sealed class DentistryDbContext(DbContextOptions<DentistryDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "dentistry";

    public const int MaxCodeLength = 30;

    public const int MaxNameLength = 120;

    public const int MaxReasonLength = 300;

    public DbSet<Procedure> Procedures => Set<Procedure>();

    public DbSet<OdontogramEntry> OdontogramEntries => Set<OdontogramEntry>();

    public DbSet<TreatmentPlan> TreatmentPlans => Set<TreatmentPlan>();

    public DbSet<TreatmentPlanItem> TreatmentPlanItems => Set<TreatmentPlanItem>();

    public DbSet<OdontogramDraft> OdontogramDrafts => Set<OdontogramDraft>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Procedure>(procedure =>
        {
            procedure.ToTable("procedures");
            procedure.HasKey(entity => entity.Id);
            procedure.Property(entity => entity.Code).HasMaxLength(MaxCodeLength).IsRequired();
            procedure.Property(entity => entity.Name).HasMaxLength(MaxNameLength).IsRequired();
            procedure.HasIndex(entity => new { entity.TenantId, entity.UnitId, entity.Code }).IsUnique();
            procedure.ToTable(table => table.HasCheckConstraint("ck_procedures_default_price", "default_price >= 0"));
        });

        modelBuilder.Entity<OdontogramEntry>(entry =>
        {
            entry.ToTable("odontogram_entries");
            entry.HasKey(entity => entity.Id);
            entry.Property(entity => entity.Faces).HasColumnType("text[]").IsRequired();
            entry.Property(entity => entity.Kind).HasMaxLength(20).IsRequired();
            entry.Property(entity => entity.Code).HasMaxLength(MaxCodeLength).IsRequired();
            entry.Property(entity => entity.Status).HasMaxLength(20);
            entry.Property(entity => entity.VoidReason).HasMaxLength(MaxReasonLength);
            entry.HasOne<Procedure>().WithMany().HasForeignKey(entity => entity.ProcedureId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne<TreatmentPlanItem>().WithMany().HasForeignKey(entity => entity.PlanItemId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne<OdontogramEntry>().WithMany().HasForeignKey(entity => entity.VoidsEntryId).OnDelete(DeleteBehavior.Restrict);
            entry.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.RecordedAt });
            entry.HasIndex(entity => entity.VoidsEntryId).IsUnique().HasFilter("voids_entry_id IS NOT NULL");
            entry.ToTable(table =>
            {
                table.HasCheckConstraint("ck_odontogram_entries_kind", "kind IN ('condition', 'procedure')");
                table.HasCheckConstraint("ck_odontogram_entries_status", "(kind = 'condition' AND status IS NULL) OR (kind = 'procedure' AND status IN ('planned', 'done'))");
                table.HasCheckConstraint("ck_odontogram_entries_void", "(voids_entry_id IS NULL) = (void_reason IS NULL)");
            });
        });

        modelBuilder.Entity<OdontogramDraft>(draft =>
        {
            draft.ToTable("odontogram_drafts");
            draft.HasKey(entity => entity.Id);
            draft.Property(entity => entity.Items).HasColumnType("jsonb").IsRequired();
            draft.Property(entity => entity.Version).IsConcurrencyToken();
            draft.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.AuthorId }).IsUnique();
            draft.HasIndex(entity => entity.ExpiresAt);
            draft.ToTable(table => table.HasCheckConstraint("ck_odontogram_drafts_version", "version > 0"));
        });

        modelBuilder.Entity<TreatmentPlan>(plan =>
        {
            plan.ToTable("treatment_plans");
            plan.HasKey(entity => entity.Id);
            plan.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            plan.HasOne<TreatmentPlan>().WithMany().HasForeignKey(entity => entity.BasedOnId).OnDelete(DeleteBehavior.Restrict);
            plan.HasIndex(entity => new { entity.TenantId, entity.PatientId, entity.Version }).IsUnique();
            plan.HasIndex(entity => new { entity.TenantId, entity.PatientId }).IsUnique().HasDatabaseName("ux_treatment_plans_one_draft").HasFilter("status = 'draft'");
            plan.HasIndex(entity => new { entity.TenantId, entity.PatientId }).IsUnique().HasDatabaseName("ux_treatment_plans_one_active").HasFilter("status = 'active'");
            plan.ToTable(table =>
            {
                table.HasCheckConstraint("ck_treatment_plans_status", "status IN ('draft', 'active', 'superseded')");
                table.HasCheckConstraint("ck_treatment_plans_version", "version > 0");
            });
        });

        modelBuilder.Entity<TreatmentPlanItem>(item =>
        {
            item.ToTable("treatment_plan_items");
            item.HasKey(entity => entity.Id);
            item.Property(entity => entity.Faces).HasColumnType("text[]").IsRequired();
            item.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            item.HasOne<TreatmentPlan>().WithMany().HasForeignKey(entity => entity.PlanId).OnDelete(DeleteBehavior.Restrict);
            item.HasOne<Procedure>().WithMany().HasForeignKey(entity => entity.ProcedureId).OnDelete(DeleteBehavior.Restrict);
            item.HasIndex(entity => new { entity.TenantId, entity.PlanId, entity.Stage, entity.Position });
            item.ToTable(table =>
            {
                table.HasCheckConstraint("ck_treatment_plan_items_status", "status IN ('pending', 'done')");
                table.HasCheckConstraint("ck_treatment_plan_items_quantity", "quantity > 0");
                table.HasCheckConstraint("ck_treatment_plan_items_price", "unit_price >= 0");
            });
        });
    }
}
