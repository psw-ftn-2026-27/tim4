using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDistricts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Districts",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Districts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DistrictBoundaryPoints",
                schema: "games",
                columns: table => new
                {
                    Order = table.Column<int>(type: "integer", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictBoundaryPoints", x => new { x.DistrictId, x.Order });
                    table.ForeignKey(
                        name: "FK_DistrictBoundaryPoints_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalSchema: "games",
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DistrictChallenges",
                schema: "games",
                columns: table => new
                {
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistrictChallenges", x => x.ChallengeId);
                    table.ForeignKey(
                        name: "FK_DistrictChallenges_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalSchema: "games",
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DistrictChallenges_DistrictId",
                schema: "games",
                table: "DistrictChallenges",
                column: "DistrictId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DistrictBoundaryPoints",
                schema: "games");

            migrationBuilder.DropTable(
                name: "DistrictChallenges",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Districts",
                schema: "games");
        }
    }
}
