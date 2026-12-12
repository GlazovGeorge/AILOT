using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPilotTeam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "JuniorName",
                table: "Pilots",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MentorUserId",
                table: "Pilots",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "JuniorName",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "MentorUserId",
                table: "Pilots");
        }
    }
}
