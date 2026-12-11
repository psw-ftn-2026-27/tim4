using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasureHuntAttemptDeadline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts");

            migrationBuilder.AddColumn<DateTime>(
                name: "Deadline",
                schema: "games",
                table: "TreasureHuntAttempts",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "games",
                table: "TreasureHuntAttempts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "HuntId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts");

            migrationBuilder.DropColumn(
                name: "Deadline",
                schema: "games",
                table: "TreasureHuntAttempts");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "games",
                table: "TreasureHuntAttempts");

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "HuntId", "UserId" },
                unique: true);
        }
    }
}
