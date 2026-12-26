using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddNadeSide : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<string>(
				name: "Side",
				table: "NadeEntries",
				type: "character varying(2)",
				maxLength: 2,
				nullable: true);

			// Demo imports recorded no side; take it from the linked tactics when they all agree on one.
			migrationBuilder.Sql("""
                UPDATE "NadeEntries" AS n
                SET "Side" = s."Side"
                FROM (
                    SELECT p."NadeEntryId" AS "Id", MIN(t."Side") AS "Side"
                    FROM "TacticPoints" AS p
                    JOIN "Tactics" AS t ON t."Id" = p."TacticId"
                    WHERE p."NadeEntryId" IS NOT NULL
                    GROUP BY p."NadeEntryId"
                    HAVING COUNT(DISTINCT t."Side") = 1
                ) AS s
                WHERE n."Id" = s."Id" AND n."ThrowX" IS NOT NULL AND n."Title" LIKE '% (z demki)';
                """);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropColumn(
				name: "Side",
				table: "NadeEntries");
		}
	}
}
