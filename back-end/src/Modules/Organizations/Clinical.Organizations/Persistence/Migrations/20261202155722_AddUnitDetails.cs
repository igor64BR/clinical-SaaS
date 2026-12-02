using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Organizations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUnitDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cep",
                schema: "organizations",
                table: "units",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "city",
                schema: "organizations",
                table: "units",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "complement",
                schema: "organizations",
                table: "units",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "district",
                schema: "organizations",
                table: "units",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                schema: "organizations",
                table: "units",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<double>(
                name: "latitude",
                schema: "organizations",
                table: "units",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "longitude",
                schema: "organizations",
                table: "units",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "number",
                schema: "organizations",
                table: "units",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "phone",
                schema: "organizations",
                table: "units",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialty",
                schema: "organizations",
                table: "units",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "dentistry");

            migrationBuilder.AddColumn<string>(
                name: "state",
                schema: "organizations",
                table: "units",
                type: "character varying(2)",
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "street",
                schema: "organizations",
                table: "units",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "time_zone",
                schema: "organizations",
                table: "units",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "America/Sao_Paulo");

            migrationBuilder.AddColumn<string>(
                name: "whats_app",
                schema: "organizations",
                table: "units",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cep",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "city",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "complement",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "district",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "is_active",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "latitude",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "longitude",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "number",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "phone",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "specialty",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "state",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "street",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "time_zone",
                schema: "organizations",
                table: "units");

            migrationBuilder.DropColumn(
                name: "whats_app",
                schema: "organizations",
                table: "units");
        }
    }
}
