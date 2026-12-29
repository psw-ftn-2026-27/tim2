using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTraitorTaskAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Answer_IsCorrect",
                schema: "games",
                table: "TraitorTasks",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Answer_OptionIndex",
                schema: "games",
                table: "TraitorTasks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastTaskAnsweredAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Answer_IsCorrect",
                schema: "games",
                table: "TraitorTasks");

            migrationBuilder.DropColumn(
                name: "Answer_OptionIndex",
                schema: "games",
                table: "TraitorTasks");

            migrationBuilder.DropColumn(
                name: "LastTaskAnsweredAt",
                schema: "games",
                table: "TraitorGames");
        }
    }
}
