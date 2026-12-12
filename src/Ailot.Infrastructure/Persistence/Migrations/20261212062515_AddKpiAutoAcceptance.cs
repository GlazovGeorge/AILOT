using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddKpiAutoAcceptance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "KpiAcceptedByDataAtUtc",
                table: "Pilots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "KpiFactImportedAtUtc",
                table: "Pilots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KpiFactSource",
                table: "Pilots",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "KpiFactValue",
                table: "Pilots",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KpiThresholdDirection",
                table: "Pilots",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "KpiThresholdValue",
                table: "Pilots",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KpiAcceptedByDataAtUtc",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "KpiFactImportedAtUtc",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "KpiFactSource",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "KpiFactValue",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "KpiThresholdDirection",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "KpiThresholdValue",
                table: "Pilots");
        }
    }
}
