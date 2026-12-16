using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Csps.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyExpenseLegacyId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LegacyId",
                table: "CompanyExpenses",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_CompanyExpenses_LegacyId",
                table: "CompanyExpenses",
                column: "LegacyId",
                unique: true,
                filter: "[LegacyId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_CompanyExpenses_LegacyId",
                table: "CompanyExpenses");

            migrationBuilder.DropColumn(
                name: "LegacyId",
                table: "CompanyExpenses");
        }
    }
}
