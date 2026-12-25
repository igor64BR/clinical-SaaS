using System;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientAccountLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "patient_account_links",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_patient_account_links", x => x.id);
                    table.CheckConstraint("ck_patient_account_links_status", "status IN ('pending', 'active')");
                    table.ForeignKey(
                        name: "fk_patient_account_links_patients_patient_id",
                        column: x => x.patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_patient_account_links_account_id_status",
                schema: "patients",
                table: "patient_account_links",
                columns: new[] { "account_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_patient_account_links_patient_id",
                schema: "patients",
                table: "patient_account_links",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_patient_account_links_tenant_id_patient_id",
                schema: "patients",
                table: "patient_account_links",
                columns: new[] { "tenant_id", "patient_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_patient_account_links_token_hash",
                schema: "patients",
                table: "patient_account_links",
                column: "token_hash",
                unique: true,
                filter: "token_hash IS NOT NULL");

            migrationBuilder.EnableTenantRls("patients", "patient_account_links");

            // The account sees its own links in every organization: confirming the token happens before a tenant is chosen.
            migrationBuilder.EnableSelfReadPolicy("patients", "patient_account_links", "account_id");
            migrationBuilder.GrantTable("patients", "patient_account_links", "SELECT, INSERT, UPDATE, DELETE", TenantRlsMigrationExtensions.AppRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("patients", "patient_account_links");
            migrationBuilder.DisableSelfReadPolicy("patients", "patient_account_links");
            migrationBuilder.DisableTenantRls("patients", "patient_account_links");

            migrationBuilder.DropTable(
                name: "patient_account_links",
                schema: "patients");
        }
    }
}
