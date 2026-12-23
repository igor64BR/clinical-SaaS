using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Dentistry.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDentistryRls : Migration
    {
        private const string Schema = "dentistry";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls(Schema, "procedures");
            migrationBuilder.EnableTenantRls(Schema, "odontogram_entries");
            migrationBuilder.EnableTenantRls(Schema, "treatment_plans");
            migrationBuilder.EnableTenantRls(Schema, "treatment_plan_items");

            migrationBuilder.GrantSchemaUsage(Schema);
            // Append-only ledger (RF-ODO-03): no UPDATE, no DELETE for any runtime role.
            migrationBuilder.GrantTable(Schema, "odontogram_entries", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            // Catalog rows are edited and deactivated, never deleted. A plan keeps its history through versions: no DELETE either.
            migrationBuilder.GrantTable(Schema, "procedures", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable(Schema, "treatment_plans", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            // Only a draft replaces its items, so the runtime role may delete them (the API never touches an active version).
            migrationBuilder.GrantTable(Schema, "treatment_plan_items", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            foreach (var table in new[] { "procedures", "odontogram_entries", "treatment_plans", "treatment_plan_items" })
            {
                migrationBuilder.GrantTable(Schema, table, "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[] { "treatment_plan_items", "treatment_plans", "odontogram_entries", "procedures" })
            {
                migrationBuilder.RevokeAll(Schema, table);
            }

            migrationBuilder.RevokeSchemaUsage(Schema);
            foreach (var table in new[] { "treatment_plan_items", "treatment_plans", "odontogram_entries", "procedures" })
            {
                migrationBuilder.DisableTenantRls(Schema, table);
            }
        }
    }
}
