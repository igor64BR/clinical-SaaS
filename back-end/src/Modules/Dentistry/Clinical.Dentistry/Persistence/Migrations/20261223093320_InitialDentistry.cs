using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Dentistry.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialDentistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dentistry");

            migrationBuilder.CreateTable(
                name: "procedures",
                schema: "dentistry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    default_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_procedures", x => x.id);
                    table.CheckConstraint("ck_procedures_default_price", "default_price >= 0");
                });

            migrationBuilder.CreateTable(
                name: "treatment_plans",
                schema: "dentistry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    based_on_id = table.Column<Guid>(type: "uuid", nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treatment_plans", x => x.id);
                    table.CheckConstraint("ck_treatment_plans_status", "status IN ('draft', 'active', 'superseded')");
                    table.CheckConstraint("ck_treatment_plans_version", "version > 0");
                    table.ForeignKey(
                        name: "fk_treatment_plans_treatment_plans_based_on_id",
                        column: x => x.based_on_id,
                        principalSchema: "dentistry",
                        principalTable: "treatment_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "treatment_plan_items",
                schema: "dentistry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    procedure_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tooth = table.Column<short>(type: "smallint", nullable: true),
                    faces = table.Column<string[]>(type: "text[]", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    stage = table.Column<short>(type: "smallint", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    done_entry_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_treatment_plan_items", x => x.id);
                    table.CheckConstraint("ck_treatment_plan_items_price", "unit_price >= 0");
                    table.CheckConstraint("ck_treatment_plan_items_quantity", "quantity > 0");
                    table.CheckConstraint("ck_treatment_plan_items_status", "status IN ('pending', 'done')");
                    table.ForeignKey(
                        name: "fk_treatment_plan_items_procedures_procedure_id",
                        column: x => x.procedure_id,
                        principalSchema: "dentistry",
                        principalTable: "procedures",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_treatment_plan_items_treatment_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "dentistry",
                        principalTable: "treatment_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "odontogram_entries",
                schema: "dentistry",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tooth = table.Column<short>(type: "smallint", nullable: false),
                    faces = table.Column<string[]>(type: "text[]", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    procedure_id = table.Column<Guid>(type: "uuid", nullable: true),
                    plan_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    evolution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    voids_entry_id = table.Column<Guid>(type: "uuid", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_odontogram_entries", x => x.id);
                    table.CheckConstraint("ck_odontogram_entries_kind", "kind IN ('condition', 'procedure')");
                    table.CheckConstraint("ck_odontogram_entries_status", "(kind = 'condition' AND status IS NULL) OR (kind = 'procedure' AND status IN ('planned', 'done'))");
                    table.CheckConstraint("ck_odontogram_entries_void", "(voids_entry_id IS NULL) = (void_reason IS NULL)");
                    table.ForeignKey(
                        name: "fk_odontogram_entries_odontogram_entries_voids_entry_id",
                        column: x => x.voids_entry_id,
                        principalSchema: "dentistry",
                        principalTable: "odontogram_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_odontogram_entries_procedures_procedure_id",
                        column: x => x.procedure_id,
                        principalSchema: "dentistry",
                        principalTable: "procedures",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_odontogram_entries_treatment_plan_items_plan_item_id",
                        column: x => x.plan_item_id,
                        principalSchema: "dentistry",
                        principalTable: "treatment_plan_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_entries_plan_item_id",
                schema: "dentistry",
                table: "odontogram_entries",
                column: "plan_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_entries_procedure_id",
                schema: "dentistry",
                table: "odontogram_entries",
                column: "procedure_id");

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_entries_tenant_id_patient_id_recorded_at",
                schema: "dentistry",
                table: "odontogram_entries",
                columns: new[] { "tenant_id", "patient_id", "recorded_at" });

            migrationBuilder.CreateIndex(
                name: "ix_odontogram_entries_voids_entry_id",
                schema: "dentistry",
                table: "odontogram_entries",
                column: "voids_entry_id",
                unique: true,
                filter: "voids_entry_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_procedures_tenant_id_unit_id_code",
                schema: "dentistry",
                table: "procedures",
                columns: new[] { "tenant_id", "unit_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_treatment_plan_items_plan_id",
                schema: "dentistry",
                table: "treatment_plan_items",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_plan_items_procedure_id",
                schema: "dentistry",
                table: "treatment_plan_items",
                column: "procedure_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_plan_items_tenant_id_plan_id_stage_position",
                schema: "dentistry",
                table: "treatment_plan_items",
                columns: new[] { "tenant_id", "plan_id", "stage", "position" });

            migrationBuilder.CreateIndex(
                name: "ix_treatment_plans_based_on_id",
                schema: "dentistry",
                table: "treatment_plans",
                column: "based_on_id");

            migrationBuilder.CreateIndex(
                name: "ix_treatment_plans_tenant_id_patient_id_version",
                schema: "dentistry",
                table: "treatment_plans",
                columns: new[] { "tenant_id", "patient_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_treatment_plans_one_active",
                schema: "dentistry",
                table: "treatment_plans",
                columns: new[] { "tenant_id", "patient_id" },
                unique: true,
                filter: "status = 'active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "odontogram_entries",
                schema: "dentistry");

            migrationBuilder.DropTable(
                name: "treatment_plan_items",
                schema: "dentistry");

            migrationBuilder.DropTable(
                name: "procedures",
                schema: "dentistry");

            migrationBuilder.DropTable(
                name: "treatment_plans",
                schema: "dentistry");
        }
    }
}
