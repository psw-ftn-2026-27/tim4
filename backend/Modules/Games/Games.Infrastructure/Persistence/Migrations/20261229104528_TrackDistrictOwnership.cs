using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackDistrictOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                schema: "games",
                table: "Districts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Version",
                schema: "games",
                table: "Districts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "DistrictCompletions",
                schema: "games",
                columns: table => new
                {
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictCompletions", x => new { x.DistrictId, x.PlayerId, x.ChallengeId });
                    table.ForeignKey(
                        name: "FK_DistrictCompletions_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalSchema: "games",
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DistrictOwnershipChanges",
                schema: "games",
                columns: table => new
                {
                    Order = table.Column<int>(type: "integer", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictOwnershipChanges", x => new { x.DistrictId, x.Order });
                    table.ForeignKey(
                        name: "FK_DistrictOwnershipChanges_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalSchema: "games",
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DistrictCompletions",
                schema: "games");

            migrationBuilder.DropTable(
                name: "DistrictOwnershipChanges",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                schema: "games",
                table: "Districts");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "games",
                table: "Districts");
        }
    }
}
