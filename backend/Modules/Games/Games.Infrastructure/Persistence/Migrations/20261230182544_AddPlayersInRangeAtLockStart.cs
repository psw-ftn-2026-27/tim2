using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayersInRangeAtLockStart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<Guid>>(
                name: "PlayersInRangeAtStartIds",
                schema: "games",
                table: "TraitorPointLocks",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLockStartRecordedAt",
                schema: "games",
                table: "TraitorGames",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlayersInRangeAtStartIds",
                schema: "games",
                table: "TraitorPointLocks");

            migrationBuilder.DropColumn(
                name: "LastLockStartRecordedAt",
                schema: "games",
                table: "TraitorGames");
        }
    }
}
