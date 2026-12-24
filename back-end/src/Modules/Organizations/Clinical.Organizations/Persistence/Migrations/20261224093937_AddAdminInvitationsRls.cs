using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Organizations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminInvitationsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("organizations", "admin_invitations");
            migrationBuilder.GrantTable("organizations", "admin_invitations", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);

            // The super admin creates and updates organizations as the app role (global table, no RLS). Never deleted.
            migrationBuilder.GrantTable("organizations", "tenants", "INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("REVOKE INSERT, UPDATE ON \"organizations\".\"tenants\" FROM clinical_app;");
            migrationBuilder.RevokeAll("organizations", "admin_invitations");
            migrationBuilder.DisableTenantRls("organizations", "admin_invitations");
        }
    }
}
