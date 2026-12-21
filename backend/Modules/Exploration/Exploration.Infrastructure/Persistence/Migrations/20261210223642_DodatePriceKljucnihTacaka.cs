using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DodatePriceKljucnihTacaka : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ListenedNarrations",
                schema: "exploration",
                table: "TourExecutions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KeyPointNarrations",
                schema: "exploration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    KeyPointId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActiveTakeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Takes = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyPointNarrations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KeyPointNarrations_KeyPointId",
                schema: "exploration",
                table: "KeyPointNarrations",
                column: "KeyPointId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KeyPointNarrations_TourId",
                schema: "exploration",
                table: "KeyPointNarrations",
                column: "TourId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeyPointNarrations",
                schema: "exploration");

            migrationBuilder.DropColumn(
                name: "ListenedNarrations",
                schema: "exploration",
                table: "TourExecutions");
        }
    }
}
