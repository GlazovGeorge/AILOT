using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSellerTelegramLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TelegramChatId",
                table: "Sellers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TelegramLinkCode",
                table: "Sellers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TelegramLinkCodeExpiresAtUtc",
                table: "Sellers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sellers_TelegramChatId",
                table: "Sellers",
                column: "TelegramChatId",
                unique: true,
                filter: "\"TelegramChatId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sellers_TelegramLinkCode",
                table: "Sellers",
                column: "TelegramLinkCode",
                unique: true,
                filter: "\"TelegramLinkCode\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sellers_TelegramChatId",
                table: "Sellers");

            migrationBuilder.DropIndex(
                name: "IX_Sellers_TelegramLinkCode",
                table: "Sellers");

            migrationBuilder.DropColumn(
                name: "TelegramChatId",
                table: "Sellers");

            migrationBuilder.DropColumn(
                name: "TelegramLinkCode",
                table: "Sellers");

            migrationBuilder.DropColumn(
                name: "TelegramLinkCodeExpiresAtUtc",
                table: "Sellers");
        }
    }
}
