using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ailot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerLinksForPilotsAndEscrows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Pilots",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "Escrows",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pilots_CustomerId",
                table: "Pilots",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Escrows_CustomerId",
                table: "Escrows",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Escrows_Customers_CustomerId",
                table: "Escrows",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Pilots_Customers_CustomerId",
                table: "Pilots",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Backfill of the rows that existed before the link. The trimmed name snapshot is the only
            // key old rows have; on a name collision the lowest customer identifier wins
            // (deterministic). Only rows without a link are touched, so the script the deploy applies
            // on production is re-run safe (idempotent) — the same filter also makes a repeated
            // backfill after a partial run a no-op.
            //
            // COLLATE "C": Customers.Name carries its own ICU collation (search columns migration),
            // Escrows.ClientName carries the database default; without an explicit collation
            // PostgreSQL refuses to compare the two columns. Byte comparison is exactly what a
            // customer-name snapshot link wants.
            migrationBuilder.Sql(
                """
                UPDATE "Escrows" AS e
                SET "CustomerId" = match."CustomerId"
                FROM (
                    SELECT btrim(e2."ClientName") COLLATE "C" AS "ClientName",
                           MIN(c."Id") AS "CustomerId"
                    FROM "Escrows" AS e2
                    JOIN "Customers" AS c
                      ON btrim(c."Name") COLLATE "C" = btrim(e2."ClientName") COLLATE "C"
                    WHERE e2."CustomerId" IS NULL
                    GROUP BY btrim(e2."ClientName") COLLATE "C"
                ) AS match
                WHERE e."CustomerId" IS NULL
                  AND btrim(e."ClientName") COLLATE "C" = match."ClientName";
                """);

            // A pilot has no customer-name snapshot at all (only ExecutorUserId), so there is no name
            // to match it by: the pilot takes the customer of its escrow — the escrow is the money the
            // customer paid for the pilot. A pilot whose escrow has no resolved customer stays
            // unlinked; the deterministic pick keeps the backfill stable on several escrows of one
            // pilot.
            migrationBuilder.Sql(
                """
                UPDATE "Pilots" AS p
                SET "CustomerId" = link."CustomerId"
                FROM (
                    SELECT DISTINCT ON (e."PilotId") e."PilotId", e."CustomerId"
                    FROM "Escrows" AS e
                    WHERE e."PilotId" IS NOT NULL
                      AND e."CustomerId" IS NOT NULL
                    ORDER BY e."PilotId", e."CreatedAtUtc", e."Id"
                ) AS link
                WHERE p."Id" = link."PilotId"
                  AND p."CustomerId" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Escrows_Customers_CustomerId",
                table: "Escrows");

            migrationBuilder.DropForeignKey(
                name: "FK_Pilots_Customers_CustomerId",
                table: "Pilots");

            migrationBuilder.DropIndex(
                name: "IX_Pilots_CustomerId",
                table: "Pilots");

            migrationBuilder.DropIndex(
                name: "IX_Escrows_CustomerId",
                table: "Escrows");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Pilots");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "Escrows");
        }
    }
}
