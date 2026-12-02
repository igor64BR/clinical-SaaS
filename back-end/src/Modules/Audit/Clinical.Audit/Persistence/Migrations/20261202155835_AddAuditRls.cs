using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Audit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("audit", "access_denied_events");
            migrationBuilder.EnableUnscopedInsertPolicy("audit", "access_denied_events");

            migrationBuilder.GrantSchemaUsage("audit");
            migrationBuilder.GrantTable("audit", "access_denied_events", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("audit", "access_denied_events", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("audit", "access_denied_events");
            migrationBuilder.RevokeSchemaUsage("audit");
            migrationBuilder.DisableUnscopedInsertPolicy("audit", "access_denied_events");
            migrationBuilder.DisableTenantRls("audit", "access_denied_events");
        }
    }
}
