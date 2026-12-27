using Clinical.Identity.Contracts;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Clinical.Identity.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options, ITenantContext tenantContext)
    : ModuleDbContext(options, tenantContext)
{
    public const string SchemaName = "identity";

    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<UnitMembership> UnitMemberships => Set<UnitMembership>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<ProfessionalRegistry> ProfessionalRegistries => Set<ProfessionalRegistry>();

    protected override string Schema => SchemaName;

    protected override void ConfigureModule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(user =>
        {
            user.ToTable("users");
            user.HasKey(entity => entity.Id);
            user.Property(entity => entity.UserName).HasMaxLength(256);
            user.Property(entity => entity.NormalizedUserName).HasMaxLength(256);
            user.Property(entity => entity.Email).HasMaxLength(256);
            user.Property(entity => entity.NormalizedEmail).HasMaxLength(256);
            user.Property(entity => entity.ConcurrencyStamp).IsConcurrencyToken();
            user.Property(entity => entity.FullName).HasMaxLength(200).IsRequired();
            user.HasIndex(entity => entity.NormalizedUserName).IsUnique();
            user.HasIndex(entity => entity.NormalizedEmail).IsUnique();
        });

        var roleConverter = new ValueConverter<TeamRole, string>(
            role => role.ToString().ToLowerInvariant(),
            text => Enum.Parse<TeamRole>(text, true));

        modelBuilder.Entity<UnitMembership>(membership =>
        {
            membership.ToTable("unit_memberships");
            membership.HasKey(entity => entity.Id);
            membership.Property(entity => entity.Role).HasConversion(roleConverter).HasMaxLength(20).IsRequired();
            membership.HasOne<AppUser>().WithMany().HasForeignKey(entity => entity.UserId).OnDelete(DeleteBehavior.Restrict);
            membership.HasIndex(entity => new { entity.UnitId, entity.UserId, entity.Role }).IsUnique();
            membership.HasIndex(entity => new { entity.UserId, entity.TenantId });
        });

        modelBuilder.Entity<RefreshToken>(token =>
        {
            token.ToTable("refresh_tokens");
            token.HasKey(entity => entity.Id);
            token.Property(entity => entity.TokenHash).HasMaxLength(64).IsRequired();
            token.HasOne<AppUser>().WithMany().HasForeignKey(entity => entity.UserId).OnDelete(DeleteBehavior.Restrict);
            token.HasIndex(entity => entity.TokenHash).IsUnique();
            token.HasIndex(entity => entity.FamilyId);
            token.HasIndex(entity => entity.UserId);
        });

        modelBuilder.Entity<PasswordResetToken>(token =>
        {
            token.ToTable("password_reset_tokens");
            token.HasKey(entity => entity.Id);
            token.Property(entity => entity.TokenHash).HasMaxLength(64).IsRequired();
            token.HasOne<AppUser>().WithMany().HasForeignKey(entity => entity.UserId).OnDelete(DeleteBehavior.Cascade);
            token.HasIndex(entity => entity.TokenHash).IsUnique();
            token.HasIndex(entity => entity.UserId);
        });

        modelBuilder.Entity<Invitation>(invitation =>
        {
            invitation.ToTable("invitations");
            invitation.HasKey(entity => entity.Id);
            invitation.Property(entity => entity.Email).HasMaxLength(320).IsRequired();
            invitation.Property(entity => entity.Role).HasConversion(roleConverter).HasMaxLength(20).IsRequired();
            invitation.Property(entity => entity.TokenHash).HasMaxLength(64).IsRequired();
            invitation.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            invitation.HasIndex(entity => entity.TokenHash).IsUnique();
            invitation.HasIndex(entity => new { entity.TenantId, entity.CreatedAt });
            invitation.HasIndex(entity => new { entity.UnitId, entity.Email, entity.Role })
                .IsUnique()
                .HasFilter("status = 'pending'");
        });

        modelBuilder.Entity<ProfessionalRegistry>(registry =>
        {
            registry.ToTable("professional_registries");
            registry.HasKey(entity => entity.Id);
            registry.Property(entity => entity.Council).HasMaxLength(10).IsRequired();
            registry.Property(entity => entity.Number).HasMaxLength(20).IsRequired();
            registry.Property(entity => entity.Uf).HasMaxLength(2).IsFixedLength().IsRequired();
            registry.Property(entity => entity.Status).HasMaxLength(20).IsRequired();
            registry.HasOne<AppUser>().WithMany().HasForeignKey(entity => entity.UserId).OnDelete(DeleteBehavior.Restrict);
            registry.HasIndex(entity => new { entity.TenantId, entity.UserId }).IsUnique();
        });
    }
}
