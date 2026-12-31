using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourSourceZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceZone_Column",
                schema: "exploration",
                table: "Tours",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceZone_Row",
                schema: "exploration",
                table: "Tours",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourceZone_Column",
                schema: "exploration",
                table: "Tours");

            migrationBuilder.DropColumn(
                name: "SourceZone_Row",
                schema: "exploration",
                table: "Tours");
        }
    }
}
