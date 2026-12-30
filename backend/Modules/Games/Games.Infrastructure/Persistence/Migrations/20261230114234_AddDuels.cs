using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDuels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Duels",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuizId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpponentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OpenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SurrenderedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    SurrenderedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Duels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DuelRounds",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    DuelId = table.Column<Guid>(type: "uuid", nullable: false),
                    Question = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DuelRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DuelRounds_Duels_DuelId",
                        column: x => x.DuelId,
                        principalSchema: "games",
                        principalTable: "Duels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DuelAnswers",
                schema: "games",
                columns: table => new
                {
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DuelRoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    Selected = table.Column<int[]>(type: "integer[]", nullable: false),
                    AnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DuelAnswers", x => new { x.DuelRoundId, x.PlayerId });
                    table.ForeignKey(
                        name: "FK_DuelAnswers_DuelRounds_DuelRoundId",
                        column: x => x.DuelRoundId,
                        principalSchema: "games",
                        principalTable: "DuelRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DuelRounds_DuelId",
                schema: "games",
                table: "DuelRounds",
                column: "DuelId");

            migrationBuilder.CreateIndex(
                name: "IX_Duels_Code",
                schema: "games",
                table: "Duels",
                column: "Code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DuelAnswers",
                schema: "games");

            migrationBuilder.DropTable(
                name: "DuelRounds",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Duels",
                schema: "games");
        }
    }
}
