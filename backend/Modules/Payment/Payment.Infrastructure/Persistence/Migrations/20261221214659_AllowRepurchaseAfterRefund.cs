using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowRepurchaseAfterRefund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PurchaseItems_BuyerId_EntityId",
                schema: "payment",
                table: "PurchaseItems");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseItems_BuyerId_EntityId",
                schema: "payment",
                table: "PurchaseItems",
                columns: new[] { "BuyerId", "EntityId" },
                unique: true,
                filter: "\"Refunded\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PurchaseItems_BuyerId_EntityId",
                schema: "payment",
                table: "PurchaseItems");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseItems_BuyerId_EntityId",
                schema: "payment",
                table: "PurchaseItems",
                columns: new[] { "BuyerId", "EntityId" },
                unique: true);
        }
    }
}
