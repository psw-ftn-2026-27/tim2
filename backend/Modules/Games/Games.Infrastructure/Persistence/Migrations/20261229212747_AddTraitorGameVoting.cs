using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTraitorGameVoting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastVotedAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VotingStartedAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Vote_VotedForPlayerId",
                schema: "games",
                table: "TraitorGamePlayers",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastVotedAt",
                schema: "games",
                table: "TraitorGames");

            migrationBuilder.DropColumn(
                name: "VotingStartedAt",
                schema: "games",
                table: "TraitorGames");

            migrationBuilder.DropColumn(
                name: "Vote_VotedForPlayerId",
                schema: "games",
                table: "TraitorGamePlayers");
        }
    }
}
