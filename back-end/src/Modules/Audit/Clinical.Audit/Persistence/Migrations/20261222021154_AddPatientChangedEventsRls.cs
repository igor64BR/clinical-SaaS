using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Audit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientChangedEventsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("audit", "patient_changed_events");
            migrationBuilder.GrantTable("audit", "patient_changed_events", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("audit", "patient_changed_events", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("audit", "patient_changed_events");
            migrationBuilder.DisableTenantRls("audit", "patient_changed_events");
        }
    }
}
