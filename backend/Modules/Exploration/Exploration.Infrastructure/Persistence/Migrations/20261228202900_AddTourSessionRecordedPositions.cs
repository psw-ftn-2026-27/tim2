using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourSessionRecordedPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RecordedPositions",
                schema: "exploration",
                table: "TourSessions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "TraveledMeters",
                schema: "exploration",
                table: "TourSessions",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecordedPositions",
                schema: "exploration",
                table: "TourSessions");

            migrationBuilder.DropColumn(
                name: "TraveledMeters",
                schema: "exploration",
                table: "TourSessions");
        }
    }
}
