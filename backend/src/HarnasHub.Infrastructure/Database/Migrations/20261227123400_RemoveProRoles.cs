using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class RemoveProRoles : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			// Without the column the values of a role would read as values of all players.
			migrationBuilder.Sql("""DELETE FROM "ProBenchmarks" WHERE "Role" IS NOT NULL;""");

			migrationBuilder.DropTable(
				name: "ProPlayerRoles");

			migrationBuilder.DropColumn(
				name: "Role",
				table: "ProBenchmarks");

			migrationBuilder.AddColumn<bool>(
				name: "SmallSample",
				table: "ProBenchmarks",
				type: "boolean",
				nullable: false,
				defaultValue: false);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			// Without the column small-sample values would read as full-sample ones.
			migrationBuilder.Sql("""DELETE FROM "ProBenchmarks" WHERE "SmallSample";""");

			migrationBuilder.DropColumn(
				name: "SmallSample",
				table: "ProBenchmarks");

			migrationBuilder.AddColumn<string>(
				name: "Role",
				table: "ProBenchmarks",
				type: "character varying(20)",
				maxLength: 20,
				nullable: true);

			migrationBuilder.CreateTable(
				name: "ProPlayerRoles",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					PlayerKey = table.Column<long>(type: "bigint", nullable: false),
					Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Scope = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_ProPlayerRoles", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_ProPlayerRoles_PlayerKey_Scope",
				table: "ProPlayerRoles",
				columns: new[] { "PlayerKey", "Scope" },
				unique: true);
		}
	}
}
