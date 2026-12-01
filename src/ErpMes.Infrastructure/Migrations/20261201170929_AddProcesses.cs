using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProcesses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MES_OPERATORS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OPERATOR_CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OPERATOR_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_MES_OPERATORS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "MES_PROCESSES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PROCESS_CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PROCESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PROCESS_DESCRIPTION = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRODUCTION_UNITS = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TIME_REQUIRED_MIN = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SETUP_REQUIRED = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SETTING_TIME_MIN = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_MES_PROCESSES", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "MES_PROCESS_OPERATORS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PROCESS_ID = table.Column<int>(type: "int", nullable: false),
                    OPERATOR_ID = table.Column<int>(type: "int", nullable: false),
                    SORT_ORDER = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_MES_PROCESS_OPERATORS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_MES_PROCESS_OPERATORS_MES_OPERATORS_OPERATOR_ID",
                        column: x => x.OPERATOR_ID,
                        principalTable: "MES_OPERATORS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MES_PROCESS_OPERATORS_MES_PROCESSES_PROCESS_ID",
                        column: x => x.PROCESS_ID,
                        principalTable: "MES_PROCESSES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MES_OPERATORS_OPERATOR_CODE",
                table: "MES_OPERATORS",
                column: "OPERATOR_CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MES_OPERATORS_OPERATOR_NAME",
                table: "MES_OPERATORS",
                column: "OPERATOR_NAME");

            migrationBuilder.CreateIndex(
                name: "IX_MES_PROCESS_OPERATORS_OPERATOR_ID",
                table: "MES_PROCESS_OPERATORS",
                column: "OPERATOR_ID");

            migrationBuilder.CreateIndex(
                name: "IX_MES_PROCESS_OPERATORS_PROCESS_ID",
                table: "MES_PROCESS_OPERATORS",
                column: "PROCESS_ID");

            migrationBuilder.CreateIndex(
                name: "UX_MES_PROCESS_OPERATORS_PROCESS_OPERATOR",
                table: "MES_PROCESS_OPERATORS",
                columns: new[] { "PROCESS_ID", "OPERATOR_ID" },
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MES_PROCESSES_PROCESS_CODE",
                table: "MES_PROCESSES",
                column: "PROCESS_CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MES_PROCESSES_PROCESS_NAME",
                table: "MES_PROCESSES",
                column: "PROCESS_NAME");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MES_PROCESS_OPERATORS");

            migrationBuilder.DropTable(
                name: "MES_OPERATORS");

            migrationBuilder.DropTable(
                name: "MES_PROCESSES");
        }
    }
}
