using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPeakConquests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PeakConquests",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Difficulty = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LastChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeakConquests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PeakChallenges",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Content_Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Content_Window_Start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Content_Window_Duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Content_RequiredParticipants = table.Column<int>(type: "integer", nullable: false),
                    Content_RangeInMeters = table.Column<int>(type: "integer", nullable: false),
                    Content_Xp = table.Column<int>(type: "integer", nullable: false),
                    Content_CompletionMessage = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Content_Location_Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Content_Location_Longitude = table.Column<double>(type: "double precision", nullable: true),
                    PeakConquestId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeakChallenges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PeakChallenges_PeakConquests_PeakConquestId",
                        column: x => x.PeakConquestId,
                        principalSchema: "games",
                        principalTable: "PeakConquests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeakChallenges_PeakConquestId",
                schema: "games",
                table: "PeakChallenges",
                column: "PeakConquestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PeakChallenges",
                schema: "games");

            migrationBuilder.DropTable(
                name: "PeakConquests",
                schema: "games");
        }
    }
}
