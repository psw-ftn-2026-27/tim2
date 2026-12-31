using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTraitorGameLeaving : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLeftAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "Settings_TraitorAbsenceLimit",
                schema: "games",
                table: "TraitorGames",
                type: "interval",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 2, 0, 0));

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSeenAt",
                schema: "games",
                table: "TraitorGamePlayers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LeftAt",
                schema: "games",
                table: "TraitorGamePlayers",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelledAt",
                schema: "games",
                table: "TraitorGames");

            migrationBuilder.DropColumn(
                name: "LastLeftAt",
                schema: "games",
                table: "TraitorGames");

            migrationBuilder.DropColumn(
                name: "Settings_TraitorAbsenceLimit",
                schema: "games",
                table: "TraitorGames");

            migrationBuilder.DropColumn(
                name: "LastSeenAt",
                schema: "games",
                table: "TraitorGamePlayers");

            migrationBuilder.DropColumn(
                name: "LeftAt",
                schema: "games",
                table: "TraitorGamePlayers");
        }
    }
}
