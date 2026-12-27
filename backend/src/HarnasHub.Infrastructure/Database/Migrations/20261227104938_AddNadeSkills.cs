using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddNadeSkills : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "NadeSkills",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					NadeEntryId = table.Column<Guid>(type: "uuid", nullable: false),
					UserId = table.Column<Guid>(type: "uuid", nullable: false),
					Level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_NadeSkills", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_NadeSkills_NadeEntryId_UserId",
				table: "NadeSkills",
				columns: new[] { "NadeEntryId", "UserId" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "NadeSkills");
		}
	}
}
