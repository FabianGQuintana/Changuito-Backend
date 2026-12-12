using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChanguitoApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPendingReportUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reports_UserId",
                table: "Reports");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_UserId_PriceId_Pending",
                table: "Reports",
                columns: new[] { "UserId", "PriceId" },
                unique: true,
                filter: "\"Status\" = 'Pending' AND \"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reports_UserId_PriceId_Pending",
                table: "Reports");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_UserId",
                table: "Reports",
                column: "UserId");
        }
    }
}
