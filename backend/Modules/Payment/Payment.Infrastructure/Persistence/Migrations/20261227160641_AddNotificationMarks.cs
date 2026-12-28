using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationMarks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "TriggeredAt",
                schema: "payment",
                table: "PriceAlerts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiryNoticeSentAt",
                schema: "payment",
                table: "GiftCards",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartNoticeSentAt",
                schema: "payment",
                table: "Discounts",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TriggeredAt",
                schema: "payment",
                table: "PriceAlerts");

            migrationBuilder.DropColumn(
                name: "ExpiryNoticeSentAt",
                schema: "payment",
                table: "GiftCards");

            migrationBuilder.DropColumn(
                name: "StartNoticeSentAt",
                schema: "payment",
                table: "Discounts");
        }
    }
}
