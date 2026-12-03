using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMasterCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_BOX_TYPES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_BOX_TYPES", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_UOMS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_UOMS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARDS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MASTER_CARD_CODE = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CUSTOMER_ID = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARDS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARDS_ERP_CUSTOMERS_CUSTOMER_ID",
                        column: x => x.CUSTOMER_ID,
                        principalTable: "ERP_CUSTOMERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_PRICE_HISTORY",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MASTER_CARD_ID = table.Column<int>(type: "int", nullable: false),
                    PACKAGE_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    QUANTITY = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PACKAGE_PRICE = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    REMARKS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CURRENCY_CODE = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "MYR"),
                    CHANGE_TYPE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_PRICE_HISTORY", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_PRICE_HISTORY_ERP_MASTER_CARDS_MASTER_CARD_ID",
                        column: x => x.MASTER_CARD_ID,
                        principalTable: "ERP_MASTER_CARDS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_PRICES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MASTER_CARD_ID = table.Column<int>(type: "int", nullable: false),
                    PACKAGE_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    QUANTITY = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PACKAGE_PRICE = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    REMARKS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CURRENCY_CODE = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "MYR"),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_PRICES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_PRICES_ERP_MASTER_CARDS_MASTER_CARD_ID",
                        column: x => x.MASTER_CARD_ID,
                        principalTable: "ERP_MASTER_CARDS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_REVISIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MASTER_CARD_ID = table.Column<int>(type: "int", nullable: false),
                    VERSION = table.Column<int>(type: "int", nullable: false),
                    MODEL = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PART_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BOX_TYPE_ID = table.Column<int>(type: "int", nullable: true),
                    UOM_ID = table.Column<int>(type: "int", nullable: false),
                    BOARD_QUALITY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FLUTE_TYPE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FSC = table.Column<bool>(type: "bit", nullable: true),
                    HS_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TAX_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LENGTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    WIDTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    HEIGHT = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    SHEET_SIZE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SCORING_LENGTHWISE = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    BLANK_LENGTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CUT = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CD_TRIM = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ACTUAL_LENGTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    SCORING_WIDTHWISE = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    CR_OUT = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    TRIM = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    ACTUAL_WIDTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    PAPER_WIDTH = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    PAPER_TRIM = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    JOINT = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    JOINT_TYPE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NUMBER_OF_PRINTING_COLOR = table.Column<int>(type: "int", nullable: true),
                    COLOUR1 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COLOUR2 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COLOUR3 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COLOUR4 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COLOUR5 = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    REMARKS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DC_REQUIREMENTS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    JOINT_REQUIREMENTS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ASSEMBLY_REQUIREMENTS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DELIVERY_REQUIREMENTS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SHIPPING_REQUIREMENTS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ARTWORK_FILE_NAME = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ARTWORK_CONTENT_TYPE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ARTWORK_DATA = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    ARTWORK_SIZE_BYTES = table.Column<long>(type: "bigint", nullable: false),
                    APPROVED_AT_UTC = table.Column<DateTime>(type: "datetime2", nullable: true),
                    APPROVED_BY = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CONCURRENCY_STAMP = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_REVISIONS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_REVISIONS_ERP_MASTER_CARDS_MASTER_CARD_ID",
                        column: x => x.MASTER_CARD_ID,
                        principalTable: "ERP_MASTER_CARDS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_REVISIONS_ERP_MASTER_CARD_BOX_TYPES_BOX_TYPE_ID",
                        column: x => x.BOX_TYPE_ID,
                        principalTable: "ERP_MASTER_CARD_BOX_TYPES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_REVISIONS_UOMS_UOM_ID",
                        column: x => x.UOM_ID,
                        principalTable: "ERP_MASTER_CARD_UOMS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_MASTER_CARD_PROCESS_STEPS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    REVISION_ID = table.Column<int>(type: "int", nullable: false),
                    PROCESS_ID = table.Column<int>(type: "int", nullable: false),
                    SORT_ORDER = table.Column<int>(type: "int", nullable: false),
                    PROCESS_CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PROCESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PRODUCTION_UNITS = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TIME_REQUIRED_MIN = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OPERATOR_NAMES = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ERP_MASTER_CARD_PROCESS_STEPS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_PROCESS_STEPS_MASTER_CARD_REVISIONS_REVISION_ID",
                        column: x => x.REVISION_ID,
                        principalTable: "ERP_MASTER_CARD_REVISIONS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ERP_MASTER_CARD_PROCESS_STEPS_PROCESSES_PROCESS_ID",
                        column: x => x.PROCESS_ID,
                        principalTable: "MES_PROCESSES",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_BOX_TYPES_CODE",
                table: "ERP_MASTER_CARD_BOX_TYPES",
                column: "CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_PRICE_HISTORY_CARD_DATE",
                table: "ERP_MASTER_CARD_PRICE_HISTORY",
                columns: new[] { "MASTER_CARD_ID", "CREATED_AT_UTC" });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_PRICES_MASTER_CARD_ID",
                table: "ERP_MASTER_CARD_PRICES",
                column: "MASTER_CARD_ID");

            migrationBuilder.CreateIndex(
                name: "UX_ERP_MASTER_CARD_PRICES_CARD_PACKAGE_QUANTITY",
                table: "ERP_MASTER_CARD_PRICES",
                columns: new[] { "MASTER_CARD_ID", "PACKAGE_CODE", "QUANTITY" },
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_PROCESS_STEPS_PROCESS_ID",
                table: "ERP_MASTER_CARD_PROCESS_STEPS",
                column: "PROCESS_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_PROCESS_STEPS_REVISION_ORDER",
                table: "ERP_MASTER_CARD_PROCESS_STEPS",
                columns: new[] { "REVISION_ID", "SORT_ORDER" });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_REVISIONS_BOX_TYPE_ID",
                table: "ERP_MASTER_CARD_REVISIONS",
                column: "BOX_TYPE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_REVISIONS_MASTER_CARD_ID",
                table: "ERP_MASTER_CARD_REVISIONS",
                column: "MASTER_CARD_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_REVISIONS_UOM_ID",
                table: "ERP_MASTER_CARD_REVISIONS",
                column: "UOM_ID");

            migrationBuilder.CreateIndex(
                name: "UX_ERP_MASTER_CARD_REVISIONS_CARD_VERSION",
                table: "ERP_MASTER_CARD_REVISIONS",
                columns: new[] { "MASTER_CARD_ID", "VERSION" },
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARD_UOMS_CODE",
                table: "ERP_MASTER_CARD_UOMS",
                column: "CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARDS_CUSTOMER_ID",
                table: "ERP_MASTER_CARDS",
                column: "CUSTOMER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARDS_IS_ACTIVE",
                table: "ERP_MASTER_CARDS",
                column: "IS_ACTIVE");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_MASTER_CARDS_MASTER_CARD_CODE",
                table: "ERP_MASTER_CARDS",
                column: "MASTER_CARD_CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_PRICE_HISTORY");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_PRICES");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_PROCESS_STEPS");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_REVISIONS");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARDS");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_BOX_TYPES");

            migrationBuilder.DropTable(
                name: "ERP_MASTER_CARD_UOMS");
        }
    }
}
