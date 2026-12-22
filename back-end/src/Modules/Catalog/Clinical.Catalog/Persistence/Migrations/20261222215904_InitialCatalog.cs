using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Catalog.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "catalog");

            migrationBuilder.CreateTable(
                name: "services",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    name_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_services", x => x.id);
                    table.CheckConstraint("ck_services_duration", "duration_minutes BETWEEN 5 AND 480");
                    table.CheckConstraint("ck_services_price", "price >= 0");
                });

            migrationBuilder.CreateTable(
                name: "service_clinicians",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_clinicians", x => x.id);
                    table.ForeignKey(
                        name: "fk_service_clinicians_services_service_id",
                        column: x => x.service_id,
                        principalSchema: "catalog",
                        principalTable: "services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_service_clinicians_service_id_unit_id_clinician_user_id",
                schema: "catalog",
                table: "service_clinicians",
                columns: new[] { "service_id", "unit_id", "clinician_user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_service_clinicians_tenant_id_unit_id_clinician_user_id",
                schema: "catalog",
                table: "service_clinicians",
                columns: new[] { "tenant_id", "unit_id", "clinician_user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_services_tenant_id_name_key",
                schema: "catalog",
                table: "services",
                columns: new[] { "tenant_id", "name_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_clinicians",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "services",
                schema: "catalog");
        }
    }
}
