using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("patients", "patients");
            migrationBuilder.EnableTenantRls("patients", "guardianships");

            migrationBuilder.GrantSchemaUsage("patients");
            migrationBuilder.GrantTable("patients", "patients", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("patients", "guardianships", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("patients", "patients", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("patients", "guardianships", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("patients", "guardianships");
            migrationBuilder.RevokeAll("patients", "patients");
            migrationBuilder.RevokeSchemaUsage("patients");
            migrationBuilder.DisableTenantRls("patients", "guardianships");
            migrationBuilder.DisableTenantRls("patients", "patients");
        }
    }
}
