using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyAnalyses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanyAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InputText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    InputKind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CandidatesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ConfirmedCompanyJson = table.Column<string>(type: "jsonb", nullable: true),
                    ResultJson = table.Column<string>(type: "jsonb", nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Progress = table.Column<int>(type: "integer", nullable: false),
                    Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyAnalyses", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyAnalyses_ExpiresAtUtc",
                table: "CompanyAnalyses",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyAnalyses_Status_CreatedAtUtc",
                table: "CompanyAnalyses",
                columns: new[] { "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyAnalyses");
        }
    }
}
