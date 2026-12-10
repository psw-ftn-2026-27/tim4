using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasureHuntAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_HuntId_UserId",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "HuntId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TreasureHuntAttempts",
                schema: "games");
        }
    }
}
