using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundProcessing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseItemId",
                schema: "payment",
                table: "WalletTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RefundRequestId",
                schema: "payment",
                table: "WalletTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Refunded",
                schema: "payment",
                table: "PurchaseItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PurchaseItemId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "RefundRequestId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "Refunded",
                schema: "payment",
                table: "PurchaseItems");
        }
    }
}
