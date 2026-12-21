using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasureHunts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TreasureHunts",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    XpReward = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Quiz = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreasureHunts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HuntLocationChallenges",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNumber = table.Column<int>(type: "integer", nullable: false),
                    StartLatitude = table.Column<double>(type: "double precision", nullable: false),
                    StartLongitude = table.Column<double>(type: "double precision", nullable: false),
                    TreasureHuntId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HuntLocationChallenges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HuntLocationChallenges_TreasureHunts_TreasureHuntId",
                        column: x => x.TreasureHuntId,
                        principalSchema: "games",
                        principalTable: "TreasureHunts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TreasureHuntAttempts",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HuntId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Deadline = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentOrder = table.Column<int>(type: "integer", nullable: false),
                    FoundPointIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    QuizAnswers = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreasureHuntAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TreasureHuntAttempts_TreasureHunts_HuntId",
                        column: x => x.HuntId,
                        principalSchema: "games",
                        principalTable: "TreasureHunts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HuntHiddenLocations",
                schema: "games",
                columns: table => new
                {
                    PointId = table.Column<Guid>(type: "uuid", nullable: false),
                    HuntLocationChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    ImageAddress = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HuntHiddenLocations", x => new { x.HuntLocationChallengeId, x.PointId });
                    table.ForeignKey(
                        name: "FK_HuntHiddenLocations_HuntLocationChallenges_HuntLocationChal~",
                        column: x => x.HuntLocationChallengeId,
                        principalSchema: "games",
                        principalTable: "HuntLocationChallenges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HuntLocationChallenges_TreasureHuntId",
                schema: "games",
                table: "HuntLocationChallenges",
                column: "TreasureHuntId");

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "HuntId", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HuntHiddenLocations",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TreasureHuntAttempts",
                schema: "games");

            migrationBuilder.DropTable(
                name: "HuntLocationChallenges",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TreasureHunts",
                schema: "games");
        }
    }
}
