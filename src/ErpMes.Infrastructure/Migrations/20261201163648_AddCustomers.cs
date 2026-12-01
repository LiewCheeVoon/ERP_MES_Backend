using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ERP_CUSTOMERS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CUSTOMER_CODE = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CUSTOMER_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SHORT_NAME = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COMPANY_REG_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    INDUSTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    REMARK = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ADDRESS1 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ADDRESS2 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ADDRESS3 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ADDRESS4 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    POSTCODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    STATE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OFFICE_CONTACT_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EMAIL = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FAX = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    STATUS = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    SALES_TAX_CODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SST_REGISTERED = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    SST_REGISTRATION_NO = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DATE_SST_VERIFIED = table.Column<DateOnly>(type: "date", nullable: true),
                    CURRENCY_CODE = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "MYR"),
                    ACCOUNT_ID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GL_CODE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PAY_TERM = table.Column<int>(type: "int", nullable: true),
                    PAY_METHOD = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PAYMENT_PUNCTUALITY = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CREDIT_OK = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CREDIT_LIMIT = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CREDIT_TERM = table.Column<int>(type: "int", nullable: true),
                    NEW_CREDIT_LIMIT = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NEW_CREDIT_TERM = table.Column<int>(type: "int", nullable: true),
                    SALESMAN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CUSTOMER_SERVICE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_ERP_CUSTOMERS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_CUSTOMER_BRANCHES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CUSTOMER_ID = table.Column<int>(type: "int", nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ADDRESS = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    POSTCODE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    STATE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OFFICE_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CONTACT_PERSON = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CONTACT_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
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
                    table.PrimaryKey("PK_ERP_CUSTOMER_BRANCHES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_CUSTOMER_BRANCHES_CUSTOMERS_CUSTOMER_ID",
                        column: x => x.CUSTOMER_ID,
                        principalTable: "ERP_CUSTOMERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ERP_CUSTOMER_CONTACTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CUSTOMER_ID = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ERP_CUSTOMER_CONTACTS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ERP_CUSTOMER_CONTACTS_ERP_CUSTOMERS_CUSTOMER_ID",
                        column: x => x.CUSTOMER_ID,
                        principalTable: "ERP_CUSTOMERS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ERP_CUSTOMER_BRANCHES_CUSTOMER_ID",
                table: "ERP_CUSTOMER_BRANCHES",
                column: "CUSTOMER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_CUSTOMER_CONTACTS_CUSTOMER_ID",
                table: "ERP_CUSTOMER_CONTACTS",
                column: "CUSTOMER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_CUSTOMERS_CUSTOMER_CODE",
                table: "ERP_CUSTOMERS",
                column: "CUSTOMER_CODE",
                unique: true,
                filter: "[IS_DELETED] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_CUSTOMERS_CUSTOMER_NAME",
                table: "ERP_CUSTOMERS",
                column: "CUSTOMER_NAME");

            migrationBuilder.CreateIndex(
                name: "IX_ERP_CUSTOMERS_STATUS",
                table: "ERP_CUSTOMERS",
                column: "STATUS");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ERP_CUSTOMER_BRANCHES");

            migrationBuilder.DropTable(
                name: "ERP_CUSTOMER_CONTACTS");

            migrationBuilder.DropTable(
                name: "ERP_CUSTOMERS");
        }
    }
}
