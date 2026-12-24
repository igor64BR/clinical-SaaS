using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Audit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformAccessEventsGrants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Global table, no tenant RLS: the app role only appends; only the platform role reads (through platform.*_v).
            migrationBuilder.GrantTable("audit", "platform_access_events", "INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("audit", "platform_access_events", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("audit", "platform_access_events");
        }
    }
}
