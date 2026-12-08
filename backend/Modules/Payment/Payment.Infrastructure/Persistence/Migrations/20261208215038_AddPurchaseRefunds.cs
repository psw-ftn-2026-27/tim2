using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TourPurchaseTokens_BuyerId_TourId",
                schema: "payment",
                table: "TourPurchaseTokens");

            migrationBuilder.AddColumn<bool>(
                name: "IsRefund",
                schema: "payment",
                table: "Transactions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "GiftCardAmount",
                schema: "payment",
                table: "TourPurchaseTokens",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsReducedPrice",
                schema: "payment",
                table: "TourPurchaseTokens",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefundedAt",
                schema: "payment",
                table: "TourPurchaseTokens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TourPurchaseTokens_BuyerId_TourId",
                schema: "payment",
                table: "TourPurchaseTokens",
                columns: new[] { "BuyerId", "TourId" },
                unique: true,
                filter: "\"RefundedAt\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TourPurchaseTokens_BuyerId_TourId",
                schema: "payment",
                table: "TourPurchaseTokens");

            migrationBuilder.DropColumn(
                name: "IsRefund",
                schema: "payment",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "GiftCardAmount",
                schema: "payment",
                table: "TourPurchaseTokens");

            migrationBuilder.DropColumn(
                name: "IsReducedPrice",
                schema: "payment",
                table: "TourPurchaseTokens");

            migrationBuilder.DropColumn(
                name: "RefundedAt",
                schema: "payment",
                table: "TourPurchaseTokens");

            migrationBuilder.CreateIndex(
                name: "IX_TourPurchaseTokens_BuyerId_TourId",
                schema: "payment",
                table: "TourPurchaseTokens",
                columns: new[] { "BuyerId", "TourId" },
                unique: true);
        }
    }
}
