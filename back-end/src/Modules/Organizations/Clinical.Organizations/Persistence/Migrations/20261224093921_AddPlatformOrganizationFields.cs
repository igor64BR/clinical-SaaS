using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinical.Organizations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatformOrganizationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "cnpj",
                schema: "organizations",
                table: "tenants",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "legal_name",
                schema: "organizations",
                table: "tenants",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "slug",
                schema: "organizations",
                table: "tenants",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "status",
                schema: "organizations",
                table: "tenants",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "active");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suspended_at",
                schema: "organizations",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            // Rows that predate this change get a unique slug (their id) and the name as legal name; cnpj stays null until edited.
            migrationBuilder.Sql("UPDATE organizations.tenants SET legal_name = name, slug = id::text WHERE slug = '';");

            migrationBuilder.CreateTable(
                name: "admin_invitations",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_admin_invitations", x => x.id);
                    table.ForeignKey(
                        name: "fk_admin_invitations_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "organizations",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tenants_cnpj",
                schema: "organizations",
                table: "tenants",
                column: "cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenants_slug",
                schema: "organizations",
                table: "tenants",
                column: "slug",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_tenants_status",
                schema: "organizations",
                table: "tenants",
                sql: "status IN ('active', 'suspended')");

            migrationBuilder.CreateIndex(
                name: "ix_admin_invitations_tenant_id",
                schema: "organizations",
                table: "admin_invitations",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_admin_invitations_token_hash",
                schema: "organizations",
                table: "admin_invitations",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_invitations",
                schema: "organizations");

            migrationBuilder.DropIndex(
                name: "ix_tenants_cnpj",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropIndex(
                name: "ix_tenants_slug",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tenants_status",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "cnpj",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "legal_name",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "slug",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "status",
                schema: "organizations",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                schema: "organizations",
                table: "tenants");
        }
    }
}
