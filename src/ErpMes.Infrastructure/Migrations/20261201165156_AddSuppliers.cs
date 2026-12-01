using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSuppliers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ERP_SUPPLIERS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SUPPLIER_CODE = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SUPPLIER_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SHORT_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COMPANY_REG_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    INDUSTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    REMARK = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ADDRESS = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    POSTCODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    STATE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OFFICE_CONTACT_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EMAIL = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FAX = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    STATUS = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    CURRENCY_CODE = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "MYR"),
                    PAYMENT_METHOD = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PAYMENT_TERM = table.Column<int>(type: "int", nullable: true),
                    ACCOUNT_ID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ACCOUNT_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BANK_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GL_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SST_REGISTERED = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    SALES_TAX_CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SST_REGISTRATION_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DATE_SST_VERIFIED = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_ERP_SUPPLIERS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_SUPPLIER_BANK_ACCOUNTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SUPPLIER_ID = table.Column<int>(type: "int", nullable: false),
                    ACCOUNT_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ACCOUNT_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BANK_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_ERP_SUPPLIER_BANK_ACCOUNTS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_SUPPLIER_BANK_ACCOUNTS_SUPPLIERS_SUPPLIER_ID",
                        column: x => x.SUPPLIER_ID,
                        principalTable: "ERP_SUPPLIERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_SUPPLIER_CERTIFICATIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SUPPLIER_ID = table.Column<int>(type: "int", nullable: false),
                    FSC_LICENSE_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FSC_COC_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CERT_EXPIRY_DATE = table.Column<DateOnly>(type: "date", nullable: true),
                    CERT_TYPE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "FSC"),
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
                    table.PrimaryKey("PK_ERP_SUPPLIER_CERTIFICATIONS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_SUPPLIER_CERTIFICATIONS_SUPPLIERS_SUPPLIER_ID",
                        column: x => x.SUPPLIER_ID,
                        principalTable: "ERP_SUPPLIERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_SUPPLIER_CONTACTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SUPPLIER_ID = table.Column<int>(type: "int", nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    POSITION = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MOBILE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EMAIL = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    REMARKS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_ERP_SUPPLIER_CONTACTS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_SUPPLIER_CONTACTS_ERP_SUPPLIERS_SUPPLIER_ID",
                        column: x => x.SUPPLIER_ID,
                        principalTable: "ERP_SUPPLIERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIER_BANK_ACCOUNTS_SUPPLIER_ID",
                table: "ERP_SUPPLIER_BANK_ACCOUNTS",
                column: "SUPPLIER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIER_CERTIFICATIONS_SUPPLIER_ID",
                table: "ERP_SUPPLIER_CERTIFICATIONS",
                column: "SUPPLIER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIER_CONTACTS_SUPPLIER_ID",
                table: "ERP_SUPPLIER_CONTACTS",
                column: "SUPPLIER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIERS_STATUS",
                table: "ERP_SUPPLIERS",
                column: "STATUS");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIERS_SUPPLIER_CODE",
                table: "ERP_SUPPLIERS",
                column: "SUPPLIER_CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_SUPPLIERS_SUPPLIER_NAME",
                table: "ERP_SUPPLIERS",
                column: "SUPPLIER_NAME");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ERP_SUPPLIER_BANK_ACCOUNTS");

            migrationBuilder.DropTable(
                name: "ERP_SUPPLIER_CERTIFICATIONS");

            migrationBuilder.DropTable(
                name: "ERP_SUPPLIER_CONTACTS");

            migrationBuilder.DropTable(
                name: "ERP_SUPPLIERS");
        }
    }
}
