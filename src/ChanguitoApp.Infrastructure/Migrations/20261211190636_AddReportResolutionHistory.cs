using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChanguitoApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReportResolutionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GeneratedPriceId",
                table: "Reports",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                table: "Reports",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAtUtc",
                table: "Reports",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResolvedByUserId",
                table: "Reports",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reports_GeneratedPriceId",
                table: "Reports",
                column: "GeneratedPriceId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ResolvedAtUtc",
                table: "Reports",
                column: "ResolvedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ResolvedByUserId",
                table: "Reports",
                column: "ResolvedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_Status",
                table: "Reports",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Reports_Prices_GeneratedPriceId",
                table: "Reports",
                column: "GeneratedPriceId",
                principalTable: "Prices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Reports_Users_ResolvedByUserId",
                table: "Reports",
                column: "ResolvedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reports_Prices_GeneratedPriceId",
                table: "Reports");

            migrationBuilder.DropForeignKey(
                name: "FK_Reports_Users_ResolvedByUserId",
                table: "Reports");

            migrationBuilder.DropIndex(
                name: "IX_Reports_GeneratedPriceId",
                table: "Reports");

            migrationBuilder.DropIndex(
                name: "IX_Reports_ResolvedAtUtc",
                table: "Reports");

            migrationBuilder.DropIndex(
                name: "IX_Reports_ResolvedByUserId",
                table: "Reports");

            migrationBuilder.DropIndex(
                name: "IX_Reports_Status",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "GeneratedPriceId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolvedAtUtc",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolvedByUserId",
                table: "Reports");
        }
    }
}
