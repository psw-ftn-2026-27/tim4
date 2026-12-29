using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceAlertsAndPriceHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PriceAlertLists",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceAlertLists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PriceHistoryEntries",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegularPrice = table.Column<long>(type: "bigint", nullable: false),
                    EffectivePrice = table.Column<long>(type: "bigint", nullable: false),
                    DiscountPercent = table.Column<int>(type: "integer", nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceHistoryEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PriceAlerts",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetPrice = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    PriceAlertListId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PriceAlerts_PriceAlertLists_PriceAlertListId",
                        column: x => x.PriceAlertListId,
                        principalSchema: "payment",
                        principalTable: "PriceAlertLists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PriceAlertLists_BuyerId",
                schema: "payment",
                table: "PriceAlertLists",
                column: "BuyerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceAlerts_PriceAlertListId",
                schema: "payment",
                table: "PriceAlerts",
                column: "PriceAlertListId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceAlerts_ProductId",
                schema: "payment",
                table: "PriceAlerts",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistoryEntries_ProductId_RecordedAt",
                schema: "payment",
                table: "PriceHistoryEntries",
                columns: new[] { "ProductId", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PriceAlerts",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "PriceHistoryEntries",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "PriceAlertLists",
                schema: "payment");
        }
    }
}
