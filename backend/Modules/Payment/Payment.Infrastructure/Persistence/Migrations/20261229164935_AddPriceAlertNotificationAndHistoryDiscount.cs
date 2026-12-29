using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceAlertNotificationAndHistoryDiscount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DiscountId",
                schema: "payment",
                table: "PriceHistoryEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NotifiedAt",
                schema: "payment",
                table: "PriceAlerts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistoryEntries_DiscountId_Reason",
                schema: "payment",
                table: "PriceHistoryEntries",
                columns: new[] { "DiscountId", "Reason" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PriceHistoryEntries_DiscountId_Reason",
                schema: "payment",
                table: "PriceHistoryEntries");

            migrationBuilder.DropColumn(
                name: "DiscountId",
                schema: "payment",
                table: "PriceHistoryEntries");

            migrationBuilder.DropColumn(
                name: "NotifiedAt",
                schema: "payment",
                table: "PriceAlerts");
        }
    }
}
