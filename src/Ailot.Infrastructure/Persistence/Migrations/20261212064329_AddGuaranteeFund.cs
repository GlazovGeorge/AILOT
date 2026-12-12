using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuaranteeFund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GuaranteeFunds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BalanceKopecks = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuaranteeFunds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GuaranteeFundOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FundId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    AmountKopecks = table.Column<long>(type: "bigint", nullable: false),
                    Reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    PilotId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuaranteeFundOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuaranteeFundOperations_GuaranteeFunds_FundId",
                        column: x => x.FundId,
                        principalTable: "GuaranteeFunds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuaranteeFundOperations_CreatedAtUtc",
                table: "GuaranteeFundOperations",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_GuaranteeFundOperations_FundId",
                table: "GuaranteeFundOperations",
                column: "FundId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GuaranteeFundOperations");

            migrationBuilder.DropTable(
                name: "GuaranteeFunds");
        }
    }
}
