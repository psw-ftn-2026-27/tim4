using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DodatPlanIzvedbe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClosedPlaces",
                schema: "exploration",
                table: "TourExecutions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeclinedChanges",
                schema: "exploration",
                table: "TourExecutions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Plan",
                schema: "exploration",
                table: "TourExecutions",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClosedPlaces",
                schema: "exploration",
                table: "TourExecutions");

            migrationBuilder.DropColumn(
                name: "DeclinedChanges",
                schema: "exploration",
                table: "TourExecutions");

            migrationBuilder.DropColumn(
                name: "Plan",
                schema: "exploration",
                table: "TourExecutions");
        }
    }
}
