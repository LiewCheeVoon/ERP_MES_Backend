using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSessionsAndAbsoluteLifetime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SESSION_ID",
                table: "ERP_REFRESH_TOKENS",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ERP_USER_SESSIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<int>(type: "int", nullable: false),
                    EXPIRES_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LAST_SEEN_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    REVOKED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    REVOKED_BY_IP = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    REVOCATION_REASON = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CREATED_BY_IP = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CREATED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UPDATED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UPDATED_BY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IS_DELETED = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DELETED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DELETED_BY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ERP_USER_SESSIONS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_USER_SESSIONS_ERP_USERS_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "ERP_USERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_REFRESH_TOKENS_SESSION_ID",
                table: "ERP_REFRESH_TOKENS",
                column: "SESSION_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USER_SESSIONS_EXPIRES_AT_UTC",
                table: "ERP_USER_SESSIONS",
                column: "EXPIRES_AT_UTC");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USER_SESSIONS_USER_ID",
                table: "ERP_USER_SESSIONS",
                column: "USER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USER_SESSIONS_USER_ID_REVOKED_AT_UTC",
                table: "ERP_USER_SESSIONS",
                columns: new[] { "USER_ID", "REVOKED_AT_UTC" });

            migrationBuilder.AddForeignKey(
                name: "FK_ERP_REFRESH_TOKENS_ERP_USER_SESSIONS_SESSION_ID",
                table: "ERP_REFRESH_TOKENS",
                column: "SESSION_ID",
                principalTable: "ERP_USER_SESSIONS",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ERP_REFRESH_TOKENS_ERP_USER_SESSIONS_SESSION_ID",
                table: "ERP_REFRESH_TOKENS");

            migrationBuilder.DropTable(
                name: "ERP_USER_SESSIONS");

            migrationBuilder.DropIndex(
                name: "IX_ERP_REFRESH_TOKENS_SESSION_ID",
                table: "ERP_REFRESH_TOKENS");

            migrationBuilder.DropColumn(
                name: "SESSION_ID",
                table: "ERP_REFRESH_TOKENS");
        }
    }
}
