using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddSteamLinking : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<List<string>>(
				name: "PreviousSteamIds",
				table: "Users",
				type: "text[]",
				nullable: false,
				defaultValueSql: "'{}'::text[]");

			migrationBuilder.AddColumn<DateTime>(
				name: "SteamLinkedAtUtc",
				table: "Users",
				type: "timestamp with time zone",
				nullable: true);

			migrationBuilder.CreateTable(
				name: "SteamLinkAttempts",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					UserId = table.Column<Guid>(type: "uuid", nullable: false),
					NonceHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
					ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_SteamLinkAttempts", x => x.Id);
					table.ForeignKey(
						name: "FK_SteamLinkAttempts_Users_UserId",
						column: x => x.UserId,
						principalTable: "Users",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			// Tidy-up only: no real SteamID64 is removed or changed.
			migrationBuilder.Sql("""UPDATE "Users" SET "SteamId64" = NULLIF(btrim("SteamId64"), '') WHERE "SteamId64" IS NOT NULL;""");

			// Who owns a shared id is a human decision, so duplicates abort the whole transaction and nothing changes.
			migrationBuilder.Sql(
				"""
                DO $check$
                BEGIN
                  IF EXISTS (SELECT 1 FROM "Users" WHERE "SteamId64" IS NOT NULL
                             GROUP BY "SteamId64" HAVING count(*) > 1) THEN
                    RAISE EXCEPTION 'AddSteamLinking: duplicate SteamId64 values in "Users". Resolve them first, see docs/DEPLOYMENT.md.';
                  END IF;
                END $check$;
                """);

			migrationBuilder.CreateIndex(
				name: "IX_Users_SteamId64",
				table: "Users",
				column: "SteamId64",
				unique: true,
				filter: "\"SteamId64\" IS NOT NULL");

			migrationBuilder.CreateIndex(
				name: "IX_SteamLinkAttempts_UserId",
				table: "SteamLinkAttempts",
				column: "UserId",
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "SteamLinkAttempts");

			migrationBuilder.DropIndex(
				name: "IX_Users_SteamId64",
				table: "Users");

			migrationBuilder.DropColumn(
				name: "PreviousSteamIds",
				table: "Users");

			migrationBuilder.DropColumn(
				name: "SteamLinkedAtUtc",
				table: "Users");
		}
	}
}
