using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddPlayerGoals : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "PlayerGoals",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					UserId = table.Column<Guid>(type: "uuid", nullable: false),
					Metric = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Target = table.Column<double>(type: "double precision", nullable: false),
					Matches = table.Column<int>(type: "integer", nullable: false),
					SetByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_PlayerGoals", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_PlayerGoals_UserId_Metric",
				table: "PlayerGoals",
				columns: new[] { "UserId", "Metric" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "PlayerGoals");
		}
	}
}
