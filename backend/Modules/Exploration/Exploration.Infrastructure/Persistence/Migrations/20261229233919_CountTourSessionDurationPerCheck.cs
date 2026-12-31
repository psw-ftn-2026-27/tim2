using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CountTourSessionDurationPerCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // An active session counted its current period from ActiveSince to its last activity. That time is
            // added to the duration before the column goes, so the session keeps the duration it had.
            migrationBuilder.Sql(
                """
                UPDATE exploration."TourSessions"
                SET "AccumulatedActiveDuration" = "AccumulatedActiveDuration" + ("LastActivityAt" - "ActiveSince")
                WHERE "Status" = 'Active' AND "LastActivityAt" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "ActiveSince",
                schema: "exploration",
                table: "TourSessions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ActiveSince",
                schema: "exploration",
                table: "TourSessions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }
    }
}
