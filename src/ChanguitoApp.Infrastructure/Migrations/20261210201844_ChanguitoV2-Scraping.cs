using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChanguitoApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ChanguitoV2Scraping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Chain",
                table: "Retails",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "Retails",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ean",
                table: "Products",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImportRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RunStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RetailsRead = table.Column<int>(type: "integer", nullable: false),
                    RetailsCreated = table.Column<int>(type: "integer", nullable: false),
                    RowsRead = table.Column<int>(type: "integer", nullable: false),
                    RowsSkipped = table.Column<int>(type: "integer", nullable: false),
                    ProductsCreated = table.Column<int>(type: "integer", nullable: false),
                    PricesCreated = table.Column<int>(type: "integer", nullable: false),
                    PricesUnchanged = table.Column<int>(type: "integer", nullable: false),
                    Unmatched = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportRuns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RetailProducts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    RetailId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExternalId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Ean = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    RawName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    RawBrand = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    RawQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    RawUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RawPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetailProducts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetailProducts_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RetailProducts_Retails_RetailId",
                        column: x => x.RetailId,
                        principalTable: "Retails",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Retails_ExternalId",
                table: "Retails",
                column: "ExternalId",
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Ean",
                table: "Products",
                column: "Ean",
                unique: true,
                filter: "\"Ean\" IS NOT NULL AND \"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ImportRuns_StartedAt",
                table: "ImportRuns",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RetailProducts_ProductId",
                table: "RetailProducts",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_RetailProducts_RetailId_ExternalId",
                table: "RetailProducts",
                columns: new[] { "RetailId", "ExternalId" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportRuns");

            migrationBuilder.DropTable(
                name: "RetailProducts");

            migrationBuilder.DropIndex(
                name: "IX_Retails_ExternalId",
                table: "Retails");

            migrationBuilder.DropIndex(
                name: "IX_Products_Ean",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Chain",
                table: "Retails");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "Retails");

            migrationBuilder.DropColumn(
                name: "Ean",
                table: "Products");
        }
    }
}
