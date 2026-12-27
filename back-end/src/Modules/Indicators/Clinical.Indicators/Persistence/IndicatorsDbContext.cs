using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Indicators.Persistence;

public sealed class IndicatorsDbContext(DbContextOptions<IndicatorsDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "indicators";

    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<UserPreference>(preference =>
        {
            preference.ToTable("user_preferences");
            preference.HasKey(entity => new { entity.TenantId, entity.UserId });
            preference.Property(entity => entity.Period).HasMaxLength(20).IsRequired();
            preference.ToTable(table => table.HasCheckConstraint("ck_user_preferences_period", "period IN ('week', 'month', 'quarter', 'semester', 'year', 'custom')"));
        });
}
