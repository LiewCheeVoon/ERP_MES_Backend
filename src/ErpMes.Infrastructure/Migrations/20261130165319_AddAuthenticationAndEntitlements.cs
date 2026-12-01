using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthenticationAndEntitlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ERP_APPLICATIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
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
                    table.PrimaryKey("PK_ERP_APPLICATIONS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_ROLES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NORMALIZED_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ERP_ROLES", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_USERS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NORMALIZED_USER_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EMAIL = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NORMALIZED_EMAIL = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DISPLAY_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PASSWORD_HASH = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SECURITY_STAMP = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ACCESS_FAILED_COUNT = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LOCKOUT_END_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LAST_LOGIN_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_ERP_USERS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_ENTITLEMENTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    APPLICATION_MODULE_ID = table.Column<int>(type: "int", nullable: false),
                    CODE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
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
                    table.PrimaryKey("PK_ERP_ENTITLEMENTS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_ENTITLEMENTS_ERP_APPLICATIONS_APPLICATION_MODULE_ID",
                        column: x => x.APPLICATION_MODULE_ID,
                        principalTable: "ERP_APPLICATIONS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_REFRESH_TOKENS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<int>(type: "int", nullable: false),
                    TOKEN_HASH = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EXPIRES_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: false),
                    REVOKED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    REVOKED_BY_IP = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    REVOCATION_REASON = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REPLACED_BY_TOKEN_HASH = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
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
                    table.PrimaryKey("PK_ERP_REFRESH_TOKENS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_REFRESH_TOKENS_ERP_USERS_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "ERP_USERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_USER_ROLES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<int>(type: "int", nullable: false),
                    ROLE_ID = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ERP_USER_ROLES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_USER_ROLES_ERP_ROLES_ROLE_ID",
                        column: x => x.ROLE_ID,
                        principalTable: "ERP_ROLES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ERP_USER_ROLES_ERP_USERS_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "ERP_USERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_ROLE_ENTITLEMENTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ROLE_ID = table.Column<int>(type: "int", nullable: false),
                    ENTITLEMENT_ID = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ERP_ROLE_ENTITLEMENTS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_ROLE_ENTITLEMENTS_ERP_ENTITLEMENTS_ENTITLEMENT_ID",
                        column: x => x.ENTITLEMENT_ID,
                        principalTable: "ERP_ENTITLEMENTS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ERP_ROLE_ENTITLEMENTS_ERP_ROLES_ROLE_ID",
                        column: x => x.ROLE_ID,
                        principalTable: "ERP_ROLES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_APPLICATIONS_CODE",
                table: "ERP_APPLICATIONS",
                column: "CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ENTITLEMENTS_APPLICATION_MODULE_ID",
                table: "ERP_ENTITLEMENTS",
                column: "APPLICATION_MODULE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ENTITLEMENTS_CODE",
                table: "ERP_ENTITLEMENTS",
                column: "CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_REFRESH_TOKENS_TOKEN_HASH",
                table: "ERP_REFRESH_TOKENS",
                column: "TOKEN_HASH",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_REFRESH_TOKENS_USER_ID",
                table: "ERP_REFRESH_TOKENS",
                column: "USER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ROLE_ENTITLEMENTS_ENTITLEMENT_ID",
                table: "ERP_ROLE_ENTITLEMENTS",
                column: "ENTITLEMENT_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ROLE_ENTITLEMENTS_ROLE_ID_ENTITLEMENT_ID",
                table: "ERP_ROLE_ENTITLEMENTS",
                columns: new[] { "ROLE_ID", "ENTITLEMENT_ID" },
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_ROLES_NORMALIZED_NAME",
                table: "ERP_ROLES",
                column: "NORMALIZED_NAME",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USER_ROLES_ROLE_ID",
                table: "ERP_USER_ROLES",
                column: "ROLE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USER_ROLES_USER_ID_ROLE_ID",
                table: "ERP_USER_ROLES",
                columns: new[] { "USER_ID", "ROLE_ID" },
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USERS_IS_ACTIVE",
                table: "ERP_USERS",
                column: "IS_ACTIVE");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USERS_NORMALIZED_EMAIL",
                table: "ERP_USERS",
                column: "NORMALIZED_EMAIL",
                unique: true,
                filter: "[IS_DELETED] = 0 AND [NORMALIZED_EMAIL] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_USERS_NORMALIZED_USER_NAME",
                table: "ERP_USERS",
                column: "NORMALIZED_USER_NAME",
                unique: true,
                filter: "[IS_DELETED] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ERP_REFRESH_TOKENS");

            migrationBuilder.DropTable(
                name: "ERP_ROLE_ENTITLEMENTS");

            migrationBuilder.DropTable(
                name: "ERP_USER_ROLES");

            migrationBuilder.DropTable(
                name: "ERP_ENTITLEMENTS");

            migrationBuilder.DropTable(
                name: "ERP_ROLES");

            migrationBuilder.DropTable(
                name: "ERP_USERS");

            migrationBuilder.DropTable(
                name: "ERP_APPLICATIONS");
        }
    }
}
