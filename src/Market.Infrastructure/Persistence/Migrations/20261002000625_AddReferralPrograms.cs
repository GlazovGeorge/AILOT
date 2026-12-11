using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Market.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReferralPrograms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReferralProgramId",
                table: "Sellers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReferralProgramId",
                table: "Customers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReferralPrograms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ru-RU-x-icu"),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    VisitorSalt = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    FromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AttributionDays = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralPrograms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReferralVisits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReferralProgramId = table.Column<int>(type: "integer", nullable: false),
                    VisitedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VisitorHash = table.Column<string>(type: "character(32)", fixedLength: true, maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralVisits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferralVisits_ReferralPrograms_ReferralProgramId",
                        column: x => x.ReferralProgramId,
                        principalTable: "ReferralPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sellers_ReferralProgramId",
                table: "Sellers",
                column: "ReferralProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_ReferralProgramId",
                table: "Customers",
                column: "ReferralProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralPrograms_Code",
                table: "ReferralPrograms",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferralVisits_ReferralProgramId_VisitorHash",
                table: "ReferralVisits",
                columns: new[] { "ReferralProgramId", "VisitorHash" });

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_ReferralPrograms_ReferralProgramId",
                table: "Customers",
                column: "ReferralProgramId",
                principalTable: "ReferralPrograms",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Sellers_ReferralPrograms_ReferralProgramId",
                table: "Sellers",
                column: "ReferralProgramId",
                principalTable: "ReferralPrograms",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Customers_ReferralPrograms_ReferralProgramId",
                table: "Customers");

            migrationBuilder.DropForeignKey(
                name: "FK_Sellers_ReferralPrograms_ReferralProgramId",
                table: "Sellers");

            migrationBuilder.DropTable(
                name: "ReferralVisits");

            migrationBuilder.DropTable(
                name: "ReferralPrograms");

            migrationBuilder.DropIndex(
                name: "IX_Sellers_ReferralProgramId",
                table: "Sellers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_ReferralProgramId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ReferralProgramId",
                table: "Sellers");

            migrationBuilder.DropColumn(
                name: "ReferralProgramId",
                table: "Customers");
        }
    }
}
