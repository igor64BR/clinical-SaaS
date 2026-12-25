using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <summary>
    /// Hardening of the LGPD rights: <c>needs_guardian</c> flag and the scan used by the export purge. The concurrency token of
    /// <c>data_subject_requests</c> is the <c>xmin</c> system column, so no column is added for it.
    /// </summary>
    public partial class HardenLgpdRights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "needs_guardian",
                schema: "patients",
                table: "patients",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Which tenants hold expired export payloads. SECURITY DEFINER runs as the owner (no BYPASSRLS, FORCE applies), so the
            // owner gets a SELECT-only policy that the function alone uses. It returns tenant ids, never rows or payloads.
            migrationBuilder.Sql("CREATE POLICY purge_scan ON \"patients\".\"data_exports\" FOR SELECT TO clinical_migrator USING (length(payload) > 0);");
            migrationBuilder.Sql("""
                CREATE FUNCTION patients.expired_export_tenants(as_of timestamptz)
                RETURNS TABLE (tenant_id uuid)
                LANGUAGE sql
                STABLE
                SECURITY DEFINER
                SET search_path = pg_catalog, pg_temp
                AS $$
                    SELECT DISTINCT e.tenant_id
                    FROM patients.data_exports e
                    WHERE length(e.payload) > 0 AND e.expires_at <= as_of
                $$;
                """);
            migrationBuilder.Sql("REVOKE ALL ON FUNCTION patients.expired_export_tenants(timestamptz) FROM PUBLIC;");
            migrationBuilder.Sql("GRANT EXECUTE ON FUNCTION patients.expired_export_tenants(timestamptz) TO clinical_app;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION patients.expired_export_tenants(timestamptz);");
            migrationBuilder.Sql("DROP POLICY purge_scan ON \"patients\".\"data_exports\";");
            migrationBuilder.DropColumn(
                name: "needs_guardian",
                schema: "patients",
                table: "patients");
        }
    }
}
