using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialPatients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "patients");

            // Installed in the module schema: the migrator owns it, and PUBLIC has no CREATE on schema public (PostgreSQL 15+).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm SCHEMA patients;");
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS unaccent SCHEMA patients;");

            migrationBuilder.CreateTable(
                name: "patients",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    social_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    search_name = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    cpf_cipher = table.Column<byte[]>(type: "bytea", nullable: false),
                    cpf_index = table.Column<byte[]>(type: "bytea", nullable: false),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    mobile_cipher = table.Column<byte[]>(type: "bytea", nullable: false),
                    mobile_index = table.Column<byte[]>(type: "bytea", nullable: false),
                    cep = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    street = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    complement = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    district = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    origin_unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_patients", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "guardianships",
                schema: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guardian_patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    verified_by = table.Column<Guid>(type: "uuid", nullable: true),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_guardianships", x => x.id);
                    table.ForeignKey(
                        name: "fk_guardianships_patients_guardian_patient_id",
                        column: x => x.guardian_patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_guardianships_patients_patient_id",
                        column: x => x.patient_id,
                        principalSchema: "patients",
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_guardianships_guardian_patient_id",
                schema: "patients",
                table: "guardianships",
                column: "guardian_patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_guardianships_patient_id",
                schema: "patients",
                table: "guardianships",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_guardianships_tenant_id_patient_id_guardian_patient_id",
                schema: "patients",
                table: "guardianships",
                columns: new[] { "tenant_id", "patient_id", "guardian_patient_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_patients_search_name",
                schema: "patients",
                table: "patients",
                column: "search_name")
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:IndexOperators", new[] { "patients.gin_trgm_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_patients_tenant_id_cpf_index",
                schema: "patients",
                table: "patients",
                columns: new[] { "tenant_id", "cpf_index" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_patients_tenant_id_mobile_index",
                schema: "patients",
                table: "patients",
                columns: new[] { "tenant_id", "mobile_index" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "guardianships",
                schema: "patients");

            migrationBuilder.DropTable(
                name: "patients",
                schema: "patients");
        }
    }
}
