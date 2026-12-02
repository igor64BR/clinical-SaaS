using Microsoft.EntityFrameworkCore.Migrations;

namespace Clinical.SharedKernel.Persistence;

public static class TenantRlsMigrationExtensions
{
    public const string AppRole = "clinical_app";
    public const string PlatformRole = "clinical_platform";

    /// <summary>ENABLE + FORCE row level security with the standard <c>tenant_isolation</c> policy.</summary>
    public static MigrationBuilder EnableTenantRls(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        const string predicate = "tenant_id = nullif(current_setting('app.tenant_id', true), '')::uuid";
        migrationBuilder.Sql($"ALTER TABLE \"{schema}\".\"{table}\" ENABLE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"ALTER TABLE \"{schema}\".\"{table}\" FORCE ROW LEVEL SECURITY;");
        migrationBuilder.Sql(
            $"CREATE POLICY tenant_isolation ON \"{schema}\".\"{table}\" USING ({predicate}) WITH CHECK ({predicate});");
        return migrationBuilder;
    }

    public static MigrationBuilder DisableTenantRls(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        migrationBuilder.Sql($"DROP POLICY tenant_isolation ON \"{schema}\".\"{table}\";");
        migrationBuilder.Sql($"ALTER TABLE \"{schema}\".\"{table}\" NO FORCE ROW LEVEL SECURITY;");
        migrationBuilder.Sql($"ALTER TABLE \"{schema}\".\"{table}\" DISABLE ROW LEVEL SECURITY;");
        return migrationBuilder;
    }

    /// <summary>
    /// Extra permissive SELECT policy <c>self_memberships</c>: a row is visible to the user it belongs to,
    /// in any tenant. Policies are OR-ed with <c>tenant_isolation</c>; writes stay tenant-scoped.
    /// </summary>
    public static MigrationBuilder EnableSelfReadPolicy(
        this MigrationBuilder migrationBuilder,
        string schema,
        string table,
        string userColumn)
    {
        migrationBuilder.Sql(
            $"CREATE POLICY self_memberships ON \"{schema}\".\"{table}\" FOR SELECT USING (\"{userColumn}\" = nullif(current_setting('app.user_id', true), '')::uuid);");
        return migrationBuilder;
    }

    public static MigrationBuilder DisableSelfReadPolicy(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        migrationBuilder.Sql($"DROP POLICY self_memberships ON \"{schema}\".\"{table}\";");
        return migrationBuilder;
    }

    /// <summary>INSERT-only policy for rows without tenant (<c>tenant_id IS NULL</c>); such rows are readable by the platform role only.</summary>
    public static MigrationBuilder EnableUnscopedInsertPolicy(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        migrationBuilder.Sql(
            $"CREATE POLICY unscoped_insert ON \"{schema}\".\"{table}\" FOR INSERT WITH CHECK (tenant_id IS NULL OR tenant_id = nullif(current_setting('app.tenant_id', true), '')::uuid);");
        return migrationBuilder;
    }

    public static MigrationBuilder DisableUnscopedInsertPolicy(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        migrationBuilder.Sql($"DROP POLICY unscoped_insert ON \"{schema}\".\"{table}\";");
        return migrationBuilder;
    }

    /// <summary>Grants the module schema to runtime roles. Tables are granted one by one.</summary>
    public static MigrationBuilder GrantSchemaUsage(this MigrationBuilder migrationBuilder, string schema)
    {
        migrationBuilder.Sql($"GRANT USAGE ON SCHEMA \"{schema}\" TO {AppRole}, {PlatformRole};");
        return migrationBuilder;
    }

    public static MigrationBuilder RevokeSchemaUsage(this MigrationBuilder migrationBuilder, string schema)
    {
        migrationBuilder.Sql($"REVOKE USAGE ON SCHEMA \"{schema}\" FROM {AppRole}, {PlatformRole};");
        return migrationBuilder;
    }

    public static MigrationBuilder GrantTable(
        this MigrationBuilder migrationBuilder,
        string schema,
        string table,
        string privileges,
        string role)
    {
        migrationBuilder.Sql($"GRANT {privileges} ON \"{schema}\".\"{table}\" TO {role};");
        return migrationBuilder;
    }

    public static MigrationBuilder RevokeAll(this MigrationBuilder migrationBuilder, string schema, string table)
    {
        migrationBuilder.Sql($"REVOKE ALL ON \"{schema}\".\"{table}\" FROM {AppRole}, {PlatformRole};");
        return migrationBuilder;
    }
}
