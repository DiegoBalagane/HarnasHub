using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddPlaybookRules : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "PlaybookRules",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MapName = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					Topic = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
					UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_PlaybookRules", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_PlaybookRules_MapName_Topic",
				table: "PlaybookRules",
				columns: new[] { "MapName", "Topic" },
				unique: true,
				filter: "\"MapName\" IS NOT NULL");

			migrationBuilder.CreateIndex(
				name: "IX_PlaybookRules_Topic",
				table: "PlaybookRules",
				column: "Topic",
				unique: true,
				filter: "\"MapName\" IS NULL");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "PlaybookRules");
		}
	}
}
