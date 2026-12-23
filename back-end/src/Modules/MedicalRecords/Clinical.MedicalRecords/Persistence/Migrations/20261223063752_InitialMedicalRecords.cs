using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.MedicalRecords.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialMedicalRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "medical_records");

            migrationBuilder.CreateTable(
                name: "medical_records",
                schema: "medical_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_medical_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "anamnesis_versions",
                schema: "medical_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medical_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    template_specialty = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    template_version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    answers = table.Column<string>(type: "jsonb", nullable: false),
                    alert_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_anamnesis_versions", x => x.id);
                    table.CheckConstraint("ck_anamnesis_versions_version", "version > 0");
                    table.ForeignKey(
                        name: "fk_anamnesis_versions_medical_records_medical_record_id",
                        column: x => x.medical_record_id,
                        principalSchema: "medical_records",
                        principalTable: "medical_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "evolutions",
                schema: "medical_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    medical_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    specialty_payload = table.Column<string>(type: "jsonb", nullable: true),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_evolutions", x => x.id);
                    table.ForeignKey(
                        name: "fk_evolutions_medical_records_medical_record_id",
                        column: x => x.medical_record_id,
                        principalSchema: "medical_records",
                        principalTable: "medical_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "addenda",
                schema: "medical_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    evolution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    text = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_addenda", x => x.id);
                    table.ForeignKey(
                        name: "fk_addenda_evolutions_evolution_id",
                        column: x => x.evolution_id,
                        principalSchema: "medical_records",
                        principalTable: "evolutions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_addenda_evolution_id",
                schema: "medical_records",
                table: "addenda",
                column: "evolution_id");

            migrationBuilder.CreateIndex(
                name: "ix_addenda_tenant_id_evolution_id_created_at",
                schema: "medical_records",
                table: "addenda",
                columns: new[] { "tenant_id", "evolution_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_anamnesis_versions_medical_record_id_version",
                schema: "medical_records",
                table: "anamnesis_versions",
                columns: new[] { "medical_record_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_evolutions_medical_record_id",
                schema: "medical_records",
                table: "evolutions",
                column: "medical_record_id");

            migrationBuilder.CreateIndex(
                name: "ix_evolutions_tenant_id_medical_record_id_created_at",
                schema: "medical_records",
                table: "evolutions",
                columns: new[] { "tenant_id", "medical_record_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_medical_records_tenant_id_patient_id",
                schema: "medical_records",
                table: "medical_records",
                columns: new[] { "tenant_id", "patient_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "addenda",
                schema: "medical_records");

            migrationBuilder.DropTable(
                name: "anamnesis_versions",
                schema: "medical_records");

            migrationBuilder.DropTable(
                name: "evolutions",
                schema: "medical_records");

            migrationBuilder.DropTable(
                name: "medical_records",
                schema: "medical_records");
        }
    }
}
