using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Identity.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentityRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("identity", "unit_memberships");
            migrationBuilder.EnableSelfReadPolicy("identity", "unit_memberships", "user_id");

            migrationBuilder.GrantSchemaUsage("identity");
            migrationBuilder.GrantTable("identity", "users", "SELECT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("identity", "unit_memberships", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("identity", "refresh_tokens", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("identity", "users", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("identity", "unit_memberships", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("identity", "refresh_tokens", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("identity", "refresh_tokens");
            migrationBuilder.RevokeAll("identity", "unit_memberships");
            migrationBuilder.RevokeAll("identity", "users");
            migrationBuilder.RevokeSchemaUsage("identity");
            migrationBuilder.DisableSelfReadPolicy("identity", "unit_memberships");
            migrationBuilder.DisableTenantRls("identity", "unit_memberships");
        }
    }
}
