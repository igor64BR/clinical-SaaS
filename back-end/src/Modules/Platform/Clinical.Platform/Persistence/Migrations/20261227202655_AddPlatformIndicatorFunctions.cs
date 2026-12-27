using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Platform.Persistence.Migrations;

/// <summary>
/// Platform indicators (RF-IND-04, RF-IND-08). Three <c>SECURITY DEFINER</c> functions return aggregates only, so the
/// platform role gets EXECUTE and no new table or column grant. The definer is the table owner (no BYPASSRLS, FORCE applies),
/// so the owner holds SELECT-only <c>platform_scan</c> policies that the functions alone use (same pattern as <c>notifications.due_tenants</c>).
/// </summary>
public partial class AddPlatformIndicatorFunctions : Migration
{
    private const string Role = TenantRlsMigrationExtensions.PlatformRole;

    private static readonly (string Schema, string Table, string Policy, string Predicate)[] Scans =
    [
        ("scheduling", "appointments", "platform_scan", "true"),
        ("payments", "charges", "platform_scan", "true"),
        ("payments", "payments", "platform_scan", "true"),
        ("payments", "refunds", "platform_scan", "true"),
        ("notifications", "outbox_messages", "dead_scan", "status = 'dead'"),
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var (schema, table, policy, predicate) in Scans)
        {
            migrationBuilder.Sql($"CREATE POLICY {policy} ON \"{schema}\".\"{table}\" FOR SELECT TO clinical_migrator USING ({predicate});");
        }

        migrationBuilder.Sql("""
            CREATE FUNCTION platform.appointment_indicators(from_utc timestamptz, to_utc timestamptz, tenant uuid DEFAULT NULL)
            RETURNS TABLE (scheduled bigint, completed bigint, cancelled_by_patient bigint, cancelled_by_clinic bigint, no_show bigint, distinct_patients bigint)
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = pg_catalog, pg_temp
            AS $$
                SELECT count(*),
                       count(*) FILTER (WHERE a.status = 'Completed'),
                       count(*) FILTER (WHERE a.status = 'CancelledByPatient'),
                       count(*) FILTER (WHERE a.status = 'CancelledByClinic'),
                       count(*) FILTER (WHERE a.status = 'NoShow'),
                       count(DISTINCT a.patient_id)
                FROM scheduling.appointments a
                WHERE a.starts_at >= from_utc AND a.starts_at < to_utc AND a.status <> 'Expired'
                  AND (tenant IS NULL OR a.tenant_id = tenant)
            $$;
            """);
        migrationBuilder.Sql("""
            CREATE FUNCTION platform.payment_indicators(from_utc timestamptz, to_utc timestamptz, tenant uuid DEFAULT NULL)
            RETURNS TABLE (payments bigint, net_revenue_cents bigint)
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = pg_catalog, pg_temp
            AS $$
                SELECT
                    (SELECT count(*) FROM payments.payments p
                      WHERE p.recorded_at >= from_utc AND p.recorded_at < to_utc AND (tenant IS NULL OR p.tenant_id = tenant)),
                    COALESCE((SELECT sum(p.amount_cents) FROM payments.payments p
                               JOIN payments.charges c ON c.id = p.charge_id
                               JOIN scheduling.appointments a ON a.id = c.appointment_id
                              WHERE a.status = 'Completed' AND a.starts_at >= from_utc AND a.starts_at < to_utc
                                AND (tenant IS NULL OR a.tenant_id = tenant)), 0)
                    - COALESCE((SELECT sum(r.amount_cents) FROM payments.refunds r
                                 JOIN payments.payments p ON p.id = r.payment_id
                                 JOIN payments.charges c ON c.id = p.charge_id
                                 JOIN scheduling.appointments a ON a.id = c.appointment_id
                                WHERE a.status = 'Completed' AND a.starts_at >= from_utc AND a.starts_at < to_utc
                                  AND (tenant IS NULL OR a.tenant_id = tenant)), 0)
            $$;
            """);
        migrationBuilder.Sql("""
            CREATE FUNCTION platform.integration_failures(from_utc timestamptz, to_utc timestamptz, tenant uuid DEFAULT NULL)
            RETURNS bigint
            LANGUAGE sql
            STABLE
            SECURITY DEFINER
            SET search_path = pg_catalog, pg_temp
            AS $$
                SELECT count(*) FROM notifications.outbox_messages m
                WHERE m.status = 'dead' AND COALESCE(m.processed_at, m.created_at) >= from_utc AND COALESCE(m.processed_at, m.created_at) < to_utc
                  AND (tenant IS NULL OR m.tenant_id = tenant)
            $$;
            """);

        foreach (var function in Functions)
        {
            migrationBuilder.Sql($"REVOKE ALL ON FUNCTION {function} FROM PUBLIC;");
            migrationBuilder.Sql($"GRANT EXECUTE ON FUNCTION {function} TO {Role};");
        }
    }

    private static readonly string[] Functions =
    [
        "platform.appointment_indicators(timestamptz, timestamptz, uuid)",
        "platform.payment_indicators(timestamptz, timestamptz, uuid)",
        "platform.integration_failures(timestamptz, timestamptz, uuid)",
    ];

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var function in Functions)
        {
            migrationBuilder.Sql($"DROP FUNCTION {function};");
        }

        foreach (var (schema, table, policy, _) in Scans)
        {
            migrationBuilder.Sql($"DROP POLICY {policy} ON \"{schema}\".\"{table}\";");
        }
    }
}
