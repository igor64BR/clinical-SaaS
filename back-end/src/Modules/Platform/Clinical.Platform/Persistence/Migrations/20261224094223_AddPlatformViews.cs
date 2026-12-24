using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Platform.Persistence.Migrations;

/// <summary>
/// D-86 / RNF-TEN-06: the platform role reads across tenants only through aggregated views (security invoker, so the role's own
/// BYPASSRLS and SELECT grants apply). Clinical and patient tables lose every platform grant.
/// </summary>
public partial class AddPlatformViews : Migration
{
    private static readonly string[] Views =
        ["organizations_v", "audit_events_v", "support_units_v", "support_team_v", "overview_v"];

    /// <summary>Tables that hold clinical or identified patient data (or secrets). The platform role never reads them.</summary>
    private static readonly (string Schema, string Table)[] Withheld =
    [
        ("patients", "patients"), ("patients", "guardianships"),
        ("medical_records", "medical_records"), ("medical_records", "anamnesis_versions"), ("medical_records", "evolutions"), ("medical_records", "addenda"),
        ("dentistry", "procedures"), ("dentistry", "odontogram_entries"), ("dentistry", "treatment_plans"), ("dentistry", "treatment_plan_items"), ("dentistry", "odontogram_drafts"),
        ("audit", "clinical_access_events"), ("audit", "patient_changed_events"),
        ("notifications", "outbox_messages"), ("notifications", "user_notifications"),
        ("identity", "refresh_tokens"),
    ];

    private static readonly string[] WithheldSchemas = ["patients", "medical_records", "dentistry", "notifications"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE VIEW platform.organizations_v WITH (security_invoker = true) AS
            SELECT t.id, t.name, t.legal_name, t.cnpj, t.slug, t.status, t.suspended_at, t.created_at,
                   (SELECT count(*) FROM organizations.units u WHERE u.tenant_id = t.id AND u.is_active)::int AS unit_count,
                   (SELECT count(DISTINCT m.user_id) FROM identity.unit_memberships m WHERE m.tenant_id = t.id)::int AS user_count
            FROM organizations.tenants t;
            """);
        migrationBuilder.Sql("""
            CREATE VIEW platform.audit_events_v WITH (security_invoker = true) AS
            SELECT e.id, 'platform'::text AS kind, e.occurred_at, e.target_tenant_id AS tenant_id, e.actor_user_id,
                   e.action::text AS action, e.reason::text AS reason, e.method::text AS method, e.route::text AS route,
                   e.result::text AS result, e.trace_id::text AS trace_id
            FROM audit.platform_access_events e
            UNION ALL
            SELECT d.id, 'denied'::text, d.occurred_at, d.tenant_id, d.user_id,
                   d.permission::text, NULL::text, d.method::text, d.route::text,
                   'denied'::text, d.trace_id::text
            FROM audit.access_denied_events d;
            """);
        migrationBuilder.Sql("""
            CREATE VIEW platform.support_units_v WITH (security_invoker = true) AS
            SELECT u.tenant_id, u.id AS unit_id, u.name::text AS name, u.is_active
            FROM organizations.units u;
            """);
        migrationBuilder.Sql("""
            CREATE VIEW platform.support_team_v WITH (security_invoker = true) AS
            SELECT m.tenant_id, m.user_id, a.full_name::text AS full_name, a.email::text AS email, m.unit_id, m.role::text AS role
            FROM identity.unit_memberships m
            JOIN identity.users a ON a.id = m.user_id;
            """);
        migrationBuilder.Sql("""
            CREATE VIEW platform.overview_v WITH (security_invoker = true) AS
            SELECT
                (SELECT count(*) FROM organizations.tenants WHERE status = 'active') AS active_organizations,
                (SELECT count(*) FROM organizations.tenants WHERE status = 'suspended') AS suspended_organizations,
                (SELECT count(DISTINCT m.user_id) FROM identity.unit_memberships m
                    JOIN organizations.tenants t ON t.id = m.tenant_id WHERE t.status = 'active') AS active_users,
                (SELECT count(*) FROM scheduling.appointments a
                    WHERE a.starts_at >= date_trunc('month', now()) AND a.starts_at < date_trunc('month', now()) + interval '1 month') AS appointments_month,
                (SELECT count(*) FROM payments.payments p
                    WHERE p.recorded_at >= date_trunc('month', now()) AND p.recorded_at < date_trunc('month', now()) + interval '1 month') AS payments_month;
            """);

        migrationBuilder.Sql($"GRANT USAGE ON SCHEMA platform TO {TenantRlsMigrationExtensions.PlatformRole};");
        foreach (var view in Views)
        {
            migrationBuilder.GrantTable("platform", view, "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        foreach (var (schema, table) in Withheld)
        {
            migrationBuilder.Sql($"REVOKE ALL ON \"{schema}\".\"{table}\" FROM {TenantRlsMigrationExtensions.PlatformRole};");
        }

        foreach (var schema in WithheldSchemas)
        {
            migrationBuilder.Sql($"REVOKE USAGE ON SCHEMA \"{schema}\" FROM {TenantRlsMigrationExtensions.PlatformRole};");
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var schema in WithheldSchemas)
        {
            migrationBuilder.Sql($"GRANT USAGE ON SCHEMA \"{schema}\" TO {TenantRlsMigrationExtensions.PlatformRole};");
        }

        foreach (var (schema, table) in Withheld)
        {
            migrationBuilder.GrantTable(schema, table, "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        foreach (var view in Views.Reverse())
        {
            migrationBuilder.Sql($"DROP VIEW platform.{view};");
        }

        migrationBuilder.Sql($"REVOKE USAGE ON SCHEMA platform FROM {TenantRlsMigrationExtensions.PlatformRole};");
    }
}
