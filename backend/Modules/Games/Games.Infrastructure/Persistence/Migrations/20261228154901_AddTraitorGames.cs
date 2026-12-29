using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTraitorGames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TraitorGames",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FailureReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    OfferEndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TasksEndAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TraitorId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastAnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Settings_OfferDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Settings_TaskPhaseDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Settings_LockDelay = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Settings_LockDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Settings_LockCount = table.Column<int>(type: "integer", nullable: false),
                    Settings_VotingDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Settings_NeighborhoodRadiusInMeters = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraitorGames", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TraitorGamePlayers",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Response = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TraitorGameId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraitorGamePlayers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TraitorGamePlayers_TraitorGames_TraitorGameId",
                        column: x => x.TraitorGameId,
                        principalSchema: "games",
                        principalTable: "TraitorGames",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TraitorTasks",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuizId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionIndex = table.Column<int>(type: "integer", nullable: false),
                    TraitorGamePlayerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraitorTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TraitorTasks_TraitorGamePlayers_TraitorGamePlayerId",
                        column: x => x.TraitorGamePlayerId,
                        principalSchema: "games",
                        principalTable: "TraitorGamePlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TraitorGamePlayers_TraitorGameId_PlayerId",
                schema: "games",
                table: "TraitorGamePlayers",
                columns: new[] { "TraitorGameId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraitorTasks_TraitorGamePlayerId",
                schema: "games",
                table: "TraitorTasks",
                column: "TraitorGamePlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TraitorTasks",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TraitorGamePlayers",
                schema: "games");

            migrationBuilder.DropTable(
                name: "TraitorGames",
                schema: "games");
        }
    }
}
