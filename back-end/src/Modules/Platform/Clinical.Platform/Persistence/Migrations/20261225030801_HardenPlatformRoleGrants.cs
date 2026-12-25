using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Platform.Persistence.Migrations;

/// <summary>
/// Least privilege for <c>clinical_platform</c>: only what the <c>platform.*_v</c> views read.
/// <c>identity.users</c> is readable by column (id, full_name, email), never password hash or stamps.
/// </summary>
public partial class HardenPlatformRoleGrants : Migration
{
    private const string Role = TenantRlsMigrationExtensions.PlatformRole;

    /// <summary>Tables no view uses. The platform role loses them.</summary>
    private static readonly (string Schema, string Table)[] Unused =
    [
        ("catalog", "services"), ("catalog", "service_clinicians"),
        ("scheduling", "working_hours"), ("scheduling", "schedule_blocks"),
        ("payments", "charges"), ("payments", "refunds"),
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"REVOKE ALL ON \"identity\".\"users\" FROM {Role};");
        migrationBuilder.Sql($"GRANT SELECT (id, full_name, email) ON \"identity\".\"users\" TO {Role};");

        // The views only count rows and filter by date; the date column is enough.
        migrationBuilder.Sql($"REVOKE ALL ON \"scheduling\".\"appointments\" FROM {Role};");
        migrationBuilder.Sql($"GRANT SELECT (starts_at) ON \"scheduling\".\"appointments\" TO {Role};");
        migrationBuilder.Sql($"REVOKE ALL ON \"payments\".\"payments\" FROM {Role};");
        migrationBuilder.Sql($"GRANT SELECT (recorded_at) ON \"payments\".\"payments\" TO {Role};");

        foreach (var (schema, table) in Unused)
        {
            migrationBuilder.Sql($"REVOKE ALL ON \"{schema}\".\"{table}\" FROM {Role};");
        }

        migrationBuilder.Sql($"REVOKE USAGE ON SCHEMA \"catalog\" FROM {Role};");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"GRANT USAGE ON SCHEMA \"catalog\" TO {Role};");
        foreach (var (schema, table) in Unused)
        {
            migrationBuilder.GrantTable(schema, table, "SELECT", Role);
        }

        migrationBuilder.Sql($"REVOKE ALL ON \"payments\".\"payments\" FROM {Role};");
        migrationBuilder.GrantTable("payments", "payments", "SELECT", Role);
        migrationBuilder.Sql($"REVOKE ALL ON \"scheduling\".\"appointments\" FROM {Role};");
        migrationBuilder.GrantTable("scheduling", "appointments", "SELECT", Role);
        migrationBuilder.Sql($"REVOKE ALL ON \"identity\".\"users\" FROM {Role};");
        migrationBuilder.GrantTable("identity", "users", "SELECT", Role);
    }
}
