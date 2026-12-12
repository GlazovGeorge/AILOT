using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPwa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PwaPushMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PwaPushMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PwaPushSubscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Topics = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PwaPushSubscriptions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PwaPushMessages_SubscriptionId",
                table: "PwaPushMessages",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_PwaPushSubscriptions_Endpoint",
                table: "PwaPushSubscriptions",
                column: "Endpoint",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PwaPushMessages");

            migrationBuilder.DropTable(
                name: "PwaPushSubscriptions");
        }
    }
}
