using System;
using System.Collections.Generic;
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
                    TreasureHuntId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AbandonReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentChallengeIndex = table.Column<int>(type: "integer", nullable: false),
                    DeadlineAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SearchRadiusInMeters = table.Column<int>(type: "integer", nullable: true),
                    DiscoveredPointNumbers = table.Column<List<int>>(type: "integer[]", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AbandonedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AwardedXp = table.Column<int>(type: "integer", nullable: true),
                    QuizProgress = table.Column<string>(type: "jsonb", nullable: false),
                    SolvedChallenges = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TreasureHuntAttempts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_Completed",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "TreasureHuntId", "PlayerId" },
                unique: true,
                filter: "\"Status\" = 'Completed'");

            migrationBuilder.CreateIndex(
                name: "IX_TreasureHuntAttempts_InProgress",
                schema: "games",
                table: "TreasureHuntAttempts",
                columns: new[] { "TreasureHuntId", "PlayerId" },
                unique: true,
                filter: "\"Status\" = 'InProgress'");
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
