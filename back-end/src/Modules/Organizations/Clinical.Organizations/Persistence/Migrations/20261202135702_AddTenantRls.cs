using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Organizations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("organizations", "units");

            migrationBuilder.GrantSchemaUsage("organizations");
            migrationBuilder.GrantTable("organizations", "tenants", "SELECT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("organizations", "units", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("organizations", "tenants", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("organizations", "units", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("organizations", "units");
            migrationBuilder.RevokeAll("organizations", "tenants");
            migrationBuilder.RevokeSchemaUsage("organizations");
            migrationBuilder.DisableTenantRls("organizations", "units");
        }
    }
}
