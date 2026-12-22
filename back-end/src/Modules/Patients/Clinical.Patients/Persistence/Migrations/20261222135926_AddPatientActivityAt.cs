using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Patients.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientActivityAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "activity_at",
                schema: "patients",
                table: "patients",
                type: "timestamp with time zone",
                nullable: false,
                computedColumnSql: "coalesce(updated_at, created_at)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "ix_patients_tenant_id_activity_at_id",
                schema: "patients",
                table: "patients",
                columns: new[] { "tenant_id", "activity_at", "id" },
                descending: new[] { false, true, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_patients_tenant_id_activity_at_id",
                schema: "patients",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "activity_at",
                schema: "patients",
                table: "patients");
        }
    }
}
