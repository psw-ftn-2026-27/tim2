using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTreasureHuntBadges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TreasureHuntBadges",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    TreasureHuntId = table.Column<Guid>(type: "uuid", nullable: false),
                    TreasureHuntName = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Place_Value = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreasureHuntBadges", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntBadges_TreasureHuntId_PlayerId",
                schema: "games",
                table: "TreasureHuntBadges",
                columns: new[] { "TreasureHuntId", "PlayerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TreasureHuntBadges",
                schema: "games");
        }
    }
}
