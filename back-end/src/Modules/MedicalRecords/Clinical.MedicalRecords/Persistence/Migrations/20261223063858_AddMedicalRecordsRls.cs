using Clinical.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.MedicalRecords.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalRecordsRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnableTenantRls("medical_records", "medical_records");
            migrationBuilder.EnableTenantRls("medical_records", "anamnesis_versions");
            migrationBuilder.EnableTenantRls("medical_records", "evolutions");
            migrationBuilder.EnableTenantRls("medical_records", "addenda");

            migrationBuilder.GrantSchemaUsage("medical_records");
            // Append-only (RF-PRO-04, RF-PRO-09): no UPDATE, no DELETE for any runtime role.
            migrationBuilder.GrantTable("medical_records", "medical_records", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("medical_records", "anamnesis_versions", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("medical_records", "evolutions", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("medical_records", "addenda", "SELECT, INSERT", TenantRlsMigrationExtensions.AppRole);
            migrationBuilder.GrantTable("medical_records", "medical_records", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("medical_records", "anamnesis_versions", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("medical_records", "evolutions", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
            migrationBuilder.GrantTable("medical_records", "addenda", "SELECT", TenantRlsMigrationExtensions.PlatformRole);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RevokeAll("medical_records", "addenda");
            migrationBuilder.RevokeAll("medical_records", "evolutions");
            migrationBuilder.RevokeAll("medical_records", "anamnesis_versions");
            migrationBuilder.RevokeAll("medical_records", "medical_records");
            migrationBuilder.RevokeSchemaUsage("medical_records");
            migrationBuilder.DisableTenantRls("medical_records", "addenda");
            migrationBuilder.DisableTenantRls("medical_records", "evolutions");
            migrationBuilder.DisableTenantRls("medical_records", "anamnesis_versions");
            migrationBuilder.DisableTenantRls("medical_records", "medical_records");
        }
    }
}
