using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPeakChallengeSolving : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PeakConquestRegistrations_ConquestId_ClubId",
                schema: "games",
                table: "PeakConquestRegistrations");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSolvedAt",
                schema: "games",
                table: "PeakConquests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                schema: "games",
                table: "PeakConquestRegistrations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastChangedAt",
                schema: "games",
                table: "PeakConquestRegistrations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                schema: "games",
                table: "PeakConquestRegistrations",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateTable(
                name: "PeakChallengeAttempts",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PeakConquestRegistrationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeakChallengeAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PeakChallengeAttempts_PeakConquestRegistrations_PeakConques~",
                        column: x => x.PeakConquestRegistrationId,
                        principalSchema: "games",
                        principalTable: "PeakConquestRegistrations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PeakChallengeParticipants",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastCheckedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EarnedXp = table.Column<int>(type: "integer", nullable: true),
                    PeakChallengeAttemptId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeakChallengeParticipants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PeakChallengeParticipants_PeakChallengeAttempts_PeakChallen~",
                        column: x => x.PeakChallengeAttemptId,
                        principalSchema: "games",
                        principalTable: "PeakChallengeAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeakConquestRegistrations_ConquestId_ClubId",
                schema: "games",
                table: "PeakConquestRegistrations",
                columns: new[] { "ConquestId", "ClubId" },
                unique: true,
                filter: "\"Status\" IN ('Active', 'Completed')");

            migrationBuilder.CreateIndex(
                name: "IX_PeakChallengeAttempts_PeakConquestRegistrationId",
                schema: "games",
                table: "PeakChallengeAttempts",
                column: "PeakConquestRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_PeakChallengeParticipants_PeakChallengeAttemptId",
                schema: "games",
                table: "PeakChallengeParticipants",
                column: "PeakChallengeAttemptId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PeakChallengeParticipants",
                schema: "games");

            migrationBuilder.DropTable(
                name: "PeakChallengeAttempts",
                schema: "games");

            migrationBuilder.DropIndex(
                name: "IX_PeakConquestRegistrations_ConquestId_ClubId",
                schema: "games",
                table: "PeakConquestRegistrations");

            migrationBuilder.DropColumn(
                name: "LastSolvedAt",
                schema: "games",
                table: "PeakConquests");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                schema: "games",
                table: "PeakConquestRegistrations");

            migrationBuilder.DropColumn(
                name: "LastChangedAt",
                schema: "games",
                table: "PeakConquestRegistrations");

            migrationBuilder.DropColumn(
                name: "xmin",
                schema: "games",
                table: "PeakConquestRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_PeakConquestRegistrations_ConquestId_ClubId",
                schema: "games",
                table: "PeakConquestRegistrations",
                columns: new[] { "ConquestId", "ClubId" },
                unique: true,
                filter: "\"Status\" = 'Active'");
        }
    }
}
