using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Audit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicalAccessEventsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("audit", "clinical_access_events");
            migrationBuilder.GrantTable("audit", "clinical_access_events", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("audit", "clinical_access_events", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("audit", "clinical_access_events");
            migrationBuilder.DisableTenantRls("audit", "clinical_access_events");
        }
    }
}
