using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSeededGrantTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IS_SEEDED",
                table: "ERP_USER_ROLES",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IS_SEEDED",
                table: "ERP_ROLE_ENTITLEMENTS",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IS_SEEDED",
                table: "ERP_USER_ROLES");

            migrationBuilder.DropColumn(
                name: "IS_SEEDED",
                table: "ERP_ROLE_ENTITLEMENTS");
        }
    }
}
