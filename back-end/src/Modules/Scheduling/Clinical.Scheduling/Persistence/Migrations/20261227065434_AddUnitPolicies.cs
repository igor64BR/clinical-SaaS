using System;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Scheduling.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUnitPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "unit_policies",
                schema: "scheduling",
                columns: table => new
                {
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    self_booking_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "AwaitingConfirmation"),
                    min_notice_hours = table.Column<int>(type: "integer", nullable: false, defaultValue: 24),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unit_policies", x => x.unit_id);
                    table.CheckConstraint("ck_unit_policies_min_notice", "min_notice_hours BETWEEN 0 AND 168");
                    table.CheckConstraint("ck_unit_policies_mode", "self_booking_mode IN ('Confirmed', 'AwaitingConfirmation')");
                });

            migrationBuilder.EnableTenantRls("scheduling", "unit_policies");
            migrationBuilder.GrantTable("scheduling", "unit_policies", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("scheduling", "unit_policies");
            migrationBuilder.DisableTenantRls("scheduling", "unit_policies");
            migrationBuilder.DropTable(
                name: "unit_policies",
                schema: "scheduling");
        }
    }
}
