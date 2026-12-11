using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSellerCreatedAtUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF Core сгенерировал defaultValue: DateTime.MinValue (01.01.0001) — у существующих
            // продавцов (заведены импортом, реальной даты подачи заявки не было) осмысленнее
            // взять момент применения миграции, чем показывать владельцу «год 1» в консоли.
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "Sellers",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "Sellers");
        }
    }
}
