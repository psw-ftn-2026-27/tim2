using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPreferredRegions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PreferredRegions",
                schema: "exploration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TouristId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferredRegions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Regions",
                schema: "exploration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Area_Center_Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Area_Center_Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Area_RadiusKm = table.Column<double>(type: "double precision", nullable: false),
                    PreferredRegionsId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Regions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Regions_PreferredRegions_PreferredRegionsId",
                        column: x => x.PreferredRegionsId,
                        principalSchema: "exploration",
                        principalTable: "PreferredRegions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PreferredRegions_TouristId",
                schema: "exploration",
                table: "PreferredRegions",
                column: "TouristId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Regions_PreferredRegionsId",
                schema: "exploration",
                table: "Regions",
                column: "PreferredRegionsId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Regions",
                schema: "exploration");

            migrationBuilder.DropTable(
                name: "PreferredRegions",
                schema: "exploration");
        }
    }
}
