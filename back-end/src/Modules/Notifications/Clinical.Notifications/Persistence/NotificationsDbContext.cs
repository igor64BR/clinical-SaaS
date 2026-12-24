using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Notifications.Persistence;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "notifications";

    public const int MaxTypeLength = 60;

    public const int MaxDedupKeyLength = 120;

    public DbSet<OutboxEntry> OutboxMessages => Set<OutboxEntry>();

    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxEntry>(message =>
        {
            message.ToTable("outbox_messages");
            message.HasKey(entity => entity.Id);
            message.Property(entity => entity.Id).ValueGeneratedNever();
            message.Property(entity => entity.Type).HasMaxLength(MaxTypeLength).IsRequired();
            message.Property(entity => entity.Payload).HasColumnType("jsonb").IsRequired();
            message.Property(entity => entity.DedupKey).HasMaxLength(MaxDedupKeyLength);
            message.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            message.Property(entity => entity.LastError).HasMaxLength(120);
            message.HasIndex(entity => new { entity.TenantId, entity.DedupKey }).IsUnique().HasFilter("status = 'pending'");
            message.HasIndex(entity => new { entity.Status, entity.NextAttemptAt });
            message.ToTable(table => table.HasCheckConstraint("ck_outbox_messages_status", "status IN ('pending', 'sent', 'dead', 'discarded')"));
        });

        modelBuilder.Entity<UserNotification>(notification =>
        {
            notification.ToTable("user_notifications");
            notification.HasKey(entity => entity.Id);
            notification.Property(entity => entity.Id).ValueGeneratedNever();
            notification.Property(entity => entity.Type).HasMaxLength(MaxTypeLength).IsRequired();
            notification.Property(entity => entity.Title).HasMaxLength(120).IsRequired();
            notification.Property(entity => entity.Body).HasMaxLength(300).IsRequired();
            notification.HasIndex(entity => new { entity.TenantId, entity.UserId, entity.CreatedAt });
        });
    }
}
