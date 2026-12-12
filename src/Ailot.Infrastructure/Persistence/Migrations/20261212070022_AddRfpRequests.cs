using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRfpRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RfpRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Kpi = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    CustomerName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AcceptedProposalId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfpRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RfpInvites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    InvitedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfpInvites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfpInvites_RfpRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "RfpRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RfpProposals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PriceKopecks = table.Column<long>(type: "bigint", nullable: false),
                    Days = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RfpProposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RfpProposals_RfpRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "RfpRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RfpInvites_RequestId_ExecutorName",
                table: "RfpInvites",
                columns: new[] { "RequestId", "ExecutorName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfpProposals_RequestId_ExecutorName",
                table: "RfpProposals",
                columns: new[] { "RequestId", "ExecutorName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RfpRequests_Status",
                table: "RfpRequests",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RfpInvites");

            migrationBuilder.DropTable(
                name: "RfpProposals");

            migrationBuilder.DropTable(
                name: "RfpRequests");
        }
    }
}
