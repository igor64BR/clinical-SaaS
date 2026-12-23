using System;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Dentistry.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOdontogramDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "odontogram_drafts",
                schema: "dentistry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    items = table.Column<string>(type: "jsonb", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_odontogram_drafts", x => x.id);
                    table.CheckConstraint("ck_odontogram_drafts_version", "version > 0");
                });

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_drafts_expires_at",
                schema: "dentistry",
                table: "odontogram_drafts",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_drafts_tenant_id_patient_id_author_id",
                schema: "dentistry",
                table: "odontogram_drafts",
                columns: new[] { "tenant_id", "patient_id", "author_id" },
                unique: true);

            migrationBuilder.EnableTenantRls("dentistry", "odontogram_drafts");
            // A draft is mutable working state, not history: its rows may be deleted by the runtime role (discard, recorded batch, expiry).
            migrationBuilder.GrantTable("dentistry", "odontogram_drafts", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("dentistry", "odontogram_drafts", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("dentistry", "odontogram_drafts");
            migrationBuilder.DisableTenantRls("dentistry", "odontogram_drafts");
            migrationBuilder.DropTable(
                name: "odontogram_drafts",
                schema: "dentistry");
        }
    }
}
