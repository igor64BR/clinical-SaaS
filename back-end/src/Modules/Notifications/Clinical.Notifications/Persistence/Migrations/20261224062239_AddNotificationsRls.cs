using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Notifications.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("notifications", "outbox_messages");
            migrationBuilder.EnableTenantRls("notifications", "user_notifications");

            migrationBuilder.GrantSchemaUsage("notifications");
            // The outbox is never deleted from the app: rows end as sent, dead or discarded.
            migrationBuilder.GrantTable("notifications", "outbox_messages", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("notifications", "user_notifications", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("notifications", "outbox_messages", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("notifications", "user_notifications", "SELECT", TenantRlsMigrationExtensions.PlatformRole);

            // Which tenants have something due. SECURITY DEFINER runs as the table owner (no BYPASSRLS, FORCE applies),
            // so the owner gets a SELECT-only policy that the function alone uses. It returns ids, never rows.
            migrationBuilder.Sql("CREATE POLICY due_scan ON \"notifications\".\"outbox_messages\" FOR SELECT TO clinical_migrator USING (status = 'pending');");
            migrationBuilder.Sql("""
                CREATE FUNCTION notifications.due_tenants(as_of timestamptz)
                RETURNS TABLE (tenant_id uuid)
                LANGUAGE sql
                STABLE
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                    SELECT DISTINCT m.tenant_id
                    FROM notifications.outbox_messages m
                    WHERE m.status = 'pending' AND m.next_attempt_at <= as_of
                $$;
                """);
            migrationBuilder.Sql("REVOKE ALL ON FUNCTION notifications.due_tenants(timestamptz) FROM PUBLIC;");
            migrationBuilder.Sql("GRANT EXECUTE ON FUNCTION notifications.due_tenants(timestamptz) TO clinical_app;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION notifications.due_tenants(timestamptz);");
            migrationBuilder.Sql("DROP POLICY due_scan ON \"notifications\".\"outbox_messages\";");
            migrationBuilder.RevokeAll("notifications", "user_notifications");
            migrationBuilder.RevokeAll("notifications", "outbox_messages");
            migrationBuilder.RevokeSchemaUsage("notifications");
            migrationBuilder.DisableTenantRls("notifications", "user_notifications");
            migrationBuilder.DisableTenantRls("notifications", "outbox_messages");
        }
    }
}
