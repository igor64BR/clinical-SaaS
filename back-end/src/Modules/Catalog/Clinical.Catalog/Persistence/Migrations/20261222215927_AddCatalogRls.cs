using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("catalog", "services");
            migrationBuilder.EnableTenantRls("catalog", "service_clinicians");

            migrationBuilder.GrantSchemaUsage("catalog");
            migrationBuilder.GrantTable("catalog", "services", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("catalog", "service_clinicians", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("catalog", "services", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("catalog", "service_clinicians", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("catalog", "service_clinicians");
            migrationBuilder.RevokeAll("catalog", "services");
            migrationBuilder.RevokeSchemaUsage("catalog");
            migrationBuilder.DisableTenantRls("catalog", "service_clinicians");
            migrationBuilder.DisableTenantRls("catalog", "services");
        }
    }
}
