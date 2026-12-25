using System;
using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLgpdRights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "anonymized_at",
                schema: "patients",
                table: "patients",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "consents",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    purpose = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    legal_basis = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    channel = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    recorded_by = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consents", x => x.id);
                    table.ForeignKey(
                        name: "fk_consents_patients_patient_id",
                        column: x => x.patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "data_subject_requests",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    opened_by = table.Column<Guid>(type: "uuid", nullable: false),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    response = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    legal_basis = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_data_subject_requests", x => x.id);
                    table.CheckConstraint("ck_data_subject_requests_status", "status IN ('open', 'done', 'rejected')");
                    table.CheckConstraint("ck_data_subject_requests_type", "type IN ('export', 'erasure', 'correction')");
                    table.ForeignKey(
                        name: "fk_data_subject_requests_patients_patient_id",
                        column: x => x.patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "data_exports",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    downloaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_data_exports", x => x.id);
                    table.ForeignKey(
                        name: "fk_data_exports_data_subject_requests_request_id",
                        column: x => x.request_id,
                        principalSchema: "patients",
                        principalTable: "data_subject_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_data_exports_patients_patient_id",
                        column: x => x.patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_patients_tenant_id_user_id",
                schema: "patients",
                table: "patients",
                columns: new[] { "tenant_id", "user_id" },
                unique: true,
                filter: "user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_consents_patient_id",
                schema: "patients",
                table: "consents",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_consents_tenant_id_patient_id_document_accepted_at",
                schema: "patients",
                table: "consents",
                columns: new[] { "tenant_id", "patient_id", "document", "accepted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_data_exports_patient_id",
                schema: "patients",
                table: "data_exports",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_data_exports_request_id",
                schema: "patients",
                table: "data_exports",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "ix_data_exports_tenant_id_patient_id_created_at",
                schema: "patients",
                table: "data_exports",
                columns: new[] { "tenant_id", "patient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_data_subject_requests_patient_id",
                schema: "patients",
                table: "data_subject_requests",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_data_subject_requests_tenant_id_patient_id_opened_at",
                schema: "patients",
                table: "data_subject_requests",
                columns: new[] { "tenant_id", "patient_id", "opened_at" });

            migrationBuilder.CreateIndex(
                name: "ix_data_subject_requests_tenant_id_status_opened_at_id",
                schema: "patients",
                table: "data_subject_requests",
                columns: new[] { "tenant_id", "status", "opened_at", "id" });

            migrationBuilder.EnableTenantRls("patients", "consents");
            migrationBuilder.EnableTenantRls("patients", "data_subject_requests");
            migrationBuilder.EnableTenantRls("patients", "data_exports");

            // The account reads its own patient rows in every tenant: sign in needs the organizations before a tenant is chosen.
            migrationBuilder.EnableSelfReadPolicy("patients", "patients", "user_id");

            // Consents are append-only (no UPDATE, no DELETE). Requests and exports are updated by the app, never deleted. The platform role gets nothing: the super admin never reads patient data.
            migrationBuilder.GrantTable("patients", "consents", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("patients", "data_subject_requests", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("patients", "data_exports", "SELECT, INSERT, UPDATE", TenantRlsMigrationExtensions.AppRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("patients", "data_exports");
            migrationBuilder.RevokeAll("patients", "data_subject_requests");
            migrationBuilder.RevokeAll("patients", "consents");
            migrationBuilder.DisableSelfReadPolicy("patients", "patients");
            migrationBuilder.DisableTenantRls("patients", "data_exports");
            migrationBuilder.DisableTenantRls("patients", "data_subject_requests");
            migrationBuilder.DisableTenantRls("patients", "consents");

            migrationBuilder.DropTable(
                name: "consents",
                schema: "patients");

            migrationBuilder.DropTable(
                name: "data_exports",
                schema: "patients");

            migrationBuilder.DropTable(
                name: "data_subject_requests",
                schema: "patients");

            migrationBuilder.DropIndex(
                name: "ix_patients_tenant_id_user_id",
                schema: "patients",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "anonymized_at",
                schema: "patients",
                table: "patients");
        }
    }
}
