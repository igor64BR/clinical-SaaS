using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Indicators.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIndicatorsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("indicators", "user_preferences");

            migrationBuilder.GrantSchemaUsage("indicators");
            migrationBuilder.GrantTable("indicators", "user_preferences", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            // No platform grant: the platform views do not read user preferences.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("indicators", "user_preferences");
            migrationBuilder.RevokeSchemaUsage("indicators");
            migrationBuilder.DisableTenantRls("indicators", "user_preferences");
        }
    }
}
