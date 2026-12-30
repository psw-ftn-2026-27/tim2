using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exploration.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTourSessionActivePeriods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "AccumulatedActiveDuration",
                schema: "exploration",
                table: "TourSessions",
                type: "interval",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<DateTime>(
                name: "ActiveSince",
                schema: "exploration",
                table: "TourSessions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Existing sessions keep the duration they had: each had one active period from its start,
            // which a completed or abandoned session has finished.
            migrationBuilder.Sql(
                """
                UPDATE exploration."TourSessions"
                SET "ActiveSince" = "StartedAt",
                    "AccumulatedActiveDuration" = CASE
                        WHEN "CompletedAt" IS NOT NULL THEN "CompletedAt" - "StartedAt"
                        WHEN "AbandonedAt" IS NOT NULL THEN "AbandonedAt" - "StartedAt"
                        ELSE INTERVAL '0'
                    END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccumulatedActiveDuration",
                schema: "exploration",
                table: "TourSessions");

            migrationBuilder.DropColumn(
                name: "ActiveSince",
                schema: "exploration",
                table: "TourSessions");
        }
    }
}
