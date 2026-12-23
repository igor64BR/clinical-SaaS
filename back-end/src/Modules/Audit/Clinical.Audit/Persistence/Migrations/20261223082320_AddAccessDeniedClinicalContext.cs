using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Audit.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessDeniedClinicalContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "action",
                schema: "audit",
                table: "access_denied_events",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "client_ip",
                schema: "audit",
                table: "access_denied_events",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "patient_id",
                schema: "audit",
                table: "access_denied_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "resource",
                schema: "audit",
                table: "access_denied_events",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "user_agent",
                schema: "audit",
                table: "access_denied_events",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "action",
                schema: "audit",
                table: "access_denied_events");

            migrationBuilder.DropColumn(
                name: "client_ip",
                schema: "audit",
                table: "access_denied_events");

            migrationBuilder.DropColumn(
                name: "patient_id",
                schema: "audit",
                table: "access_denied_events");

            migrationBuilder.DropColumn(
                name: "resource",
                schema: "audit",
                table: "access_denied_events");

            migrationBuilder.DropColumn(
                name: "user_agent",
                schema: "audit",
                table: "access_denied_events");
        }
    }
}
