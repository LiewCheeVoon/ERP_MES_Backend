using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserAdministration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CONCURRENCY_STAMP",
                table: "ERP_USERS",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CONTACT_NUMBER",
                table: "ERP_USERS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MUST_CHANGE_PASSWORD",
                table: "ERP_USERS",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SHORT_NAME",
                table: "ERP_USERS",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CONCURRENCY_STAMP",
                table: "ERP_ROLES",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ERP_ACCESS_AUDIT",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ACTION = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ACTOR_USER_ID = table.Column<int>(type: "int", nullable: true),
                    ACTOR_USER_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TARGET_TYPE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TARGET_KEY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REASON = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DETAILS_JSON = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OCCURRED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ERP_ACCESS_AUDIT", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ACCESS_AUDIT_OCCURRED_AT_UTC",
                table: "ERP_ACCESS_AUDIT",
                column: "OCCURRED_AT_UTC");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ACCESS_AUDIT_TARGET",
                table: "ERP_ACCESS_AUDIT",
                columns: new[] { "TARGET_TYPE", "TARGET_KEY" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ERP_ACCESS_AUDIT");

            migrationBuilder.DropColumn(
                name: "CONCURRENCY_STAMP",
                table: "ERP_USERS");

            migrationBuilder.DropColumn(
                name: "CONTACT_NUMBER",
                table: "ERP_USERS");

            migrationBuilder.DropColumn(
                name: "MUST_CHANGE_PASSWORD",
                table: "ERP_USERS");

            migrationBuilder.DropColumn(
                name: "SHORT_NAME",
                table: "ERP_USERS");

            migrationBuilder.DropColumn(
                name: "CONCURRENCY_STAMP",
                table: "ERP_ROLES");
        }
    }
}
