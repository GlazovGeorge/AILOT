using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixPilotDocumentVersionIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PilotDocuments_Kind_Number",
                table: "PilotDocuments");

            migrationBuilder.CreateIndex(
                name: "IX_PilotDocuments_Kind_Number_Version",
                table: "PilotDocuments",
                columns: new[] { "Kind", "Number", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PilotDocuments_Kind_Number_Version",
                table: "PilotDocuments");

            migrationBuilder.CreateIndex(
                name: "IX_PilotDocuments_Kind_Number",
                table: "PilotDocuments",
                columns: new[] { "Kind", "Number" },
                unique: true);
        }
    }
}
