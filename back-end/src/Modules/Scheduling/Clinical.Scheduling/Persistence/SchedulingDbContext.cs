using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Scheduling.Persistence;

public sealed class SchedulingDbContext(DbContextOptions<SchedulingDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "scheduling";

    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();

    public DbSet<ScheduleBlock> ScheduleBlocks => Set<ScheduleBlock>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<UnitPolicy> UnitPolicies => Set<UnitPolicy>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkingHour>(hour =>
        {
            hour.ToTable("working_hours");
            hour.HasKey(entity => entity.Id);
            hour.HasIndex(entity => new { entity.TenantId, entity.UnitId, entity.ClinicianUserId, entity.Weekday, entity.StartTime }).IsUnique();
            hour.ToTable(table => table.HasCheckConstraint("ck_working_hours_weekday", "weekday BETWEEN 0 AND 6"));
            hour.ToTable(table => table.HasCheckConstraint("ck_working_hours_range", "end_time > start_time"));
        });

        modelBuilder.Entity<ScheduleBlock>(exception =>
        {
            exception.ToTable("schedule_blocks");
            exception.HasKey(entity => entity.Id);
            exception.Property(entity => entity.Reason).HasMaxLength(120);
            exception.HasIndex(entity => new { entity.TenantId, entity.UnitId, entity.Date });
            exception.ToTable(table => table.HasCheckConstraint("ck_schedule_blocks_times", "(start_time IS NULL AND end_time IS NULL) OR (start_time IS NOT NULL AND end_time IS NOT NULL AND end_time > start_time)"));
        });

        modelBuilder.Entity<UnitPolicy>(policy =>
        {
            policy.ToTable("unit_policies");
            policy.HasKey(entity => entity.UnitId);
            policy.Property(entity => entity.SelfBookingMode).HasMaxLength(30).HasDefaultValue(UnitPolicyDefaults.SelfBookingMode).IsRequired();
            policy.Property(entity => entity.MinNoticeHours).HasDefaultValue(UnitPolicyDefaults.MinNoticeHours).HasSentinel(-1);
            policy.ToTable(table => table.HasCheckConstraint("ck_unit_policies_min_notice", "min_notice_hours BETWEEN 0 AND 168"));
            policy.ToTable(table => table.HasCheckConstraint("ck_unit_policies_mode", "self_booking_mode IN ('Confirmed', 'AwaitingConfirmation')"));
        });

        modelBuilder.Entity<Appointment>(appointment =>
        {
            appointment.ToTable("appointments");
            appointment.HasKey(entity => entity.Id);
            appointment.Property(entity => entity.ServiceName).HasMaxLength(120).IsRequired();
            appointment.Property(entity => entity.Status).HasConversion<string>().HasMaxLength(30);
            appointment.Property(entity => entity.CancelReason).HasMaxLength(200);
            appointment.Property(entity => entity.Xmin).HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
            appointment.HasIndex(entity => new { entity.TenantId, entity.UnitId, entity.StartsAt });
            appointment.HasIndex(entity => new { entity.TenantId, entity.ClinicianUserId, entity.StartsAt });
            appointment.ToTable(table => table.HasCheckConstraint("ck_appointments_range", "ends_at > starts_at"));
        });
    }
}
