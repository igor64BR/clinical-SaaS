using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Payments.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("payments", "charges");
            migrationBuilder.EnableTenantRls("payments", "payments");
            migrationBuilder.EnableTenantRls("payments", "refunds");

            migrationBuilder.GrantSchemaUsage("payments");
            // Financial records are insert-only: no UPDATE, no DELETE for any runtime role. A correction is a refund.
            migrationBuilder.GrantTable("payments", "charges", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("payments", "payments", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("payments", "refunds", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("payments", "charges", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("payments", "payments", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("payments", "refunds", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("payments", "refunds");
            migrationBuilder.RevokeAll("payments", "payments");
            migrationBuilder.RevokeAll("payments", "charges");
            migrationBuilder.RevokeSchemaUsage("payments");
            migrationBuilder.DisableTenantRls("payments", "refunds");
            migrationBuilder.DisableTenantRls("payments", "payments");
            migrationBuilder.DisableTenantRls("payments", "charges");
        }
    }
}
