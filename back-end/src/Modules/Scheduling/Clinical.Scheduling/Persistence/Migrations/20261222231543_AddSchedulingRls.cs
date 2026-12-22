using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Scheduling.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchedulingRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("scheduling", "working_hours");
            migrationBuilder.EnableTenantRls("scheduling", "schedule_blocks");
            migrationBuilder.EnableTenantRls("scheduling", "appointments");

            // Installed in the module schema: the migrator owns it, and PUBLIC has no CREATE on schema public (PostgreSQL 15+).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist SCHEMA scheduling;");

            // One clinician cannot hold two blocking appointments that overlap in time. The statuses must match AppointmentStateMachine.Blocking.
            // tenant_id keeps a user who works for two organizations from colliding across them.
            migrationBuilder.Sql(
                """
                ALTER TABLE scheduling.appointments ADD CONSTRAINT ex_appointments_no_overlap
                EXCLUDE USING gist (tenant_id WITH =, clinician_user_id WITH =, tstzrange(starts_at, ends_at, '[)') WITH &&)
                WHERE (status IN ('AwaitingPayment', 'AwaitingConfirmation', 'Confirmed', 'Completed'));
                """);

            migrationBuilder.GrantSchemaUsage("scheduling");
            migrationBuilder.GrantTable("scheduling", "working_hours", "SELECT, INSERT, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("scheduling", "schedule_blocks", "SELECT, INSERT, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("scheduling", "appointments", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("scheduling", "working_hours", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("scheduling", "schedule_blocks", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("scheduling", "appointments", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("scheduling", "appointments");
            migrationBuilder.RevokeAll("scheduling", "schedule_blocks");
            migrationBuilder.RevokeAll("scheduling", "working_hours");
            migrationBuilder.RevokeSchemaUsage("scheduling");
            migrationBuilder.Sql("ALTER TABLE scheduling.appointments DROP CONSTRAINT ex_appointments_no_overlap;");
            migrationBuilder.Sql("DROP EXTENSION IF EXISTS btree_gist;");
            migrationBuilder.DisableTenantRls("scheduling", "appointments");
            migrationBuilder.DisableTenantRls("scheduling", "schedule_blocks");
            migrationBuilder.DisableTenantRls("scheduling", "working_hours");
        }
    }
}
