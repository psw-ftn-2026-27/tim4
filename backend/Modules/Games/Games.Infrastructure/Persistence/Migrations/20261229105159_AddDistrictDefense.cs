using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDistrictDefense : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DefenseDueAtUtc",
                schema: "games",
                table: "Districts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastForfeitedAtUtc",
                schema: "games",
                table: "Districts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LastForfeitedOwnerId",
                schema: "games",
                table: "Districts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumClaimScore",
                schema: "games",
                table: "Districts",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefenseDueAtUtc",
                schema: "games",
                table: "Districts");

            migrationBuilder.DropColumn(
                name: "LastForfeitedAtUtc",
                schema: "games",
                table: "Districts");

            migrationBuilder.DropColumn(
                name: "LastForfeitedOwnerId",
                schema: "games",
                table: "Districts");

            migrationBuilder.DropColumn(
                name: "MinimumClaimScore",
                schema: "games",
                table: "Districts");
        }
    }
}
