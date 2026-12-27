using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddRoundComments : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "RoundComments",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MatchResultId = table.Column<Guid>(type: "uuid", nullable: false),
					RoundNumber = table.Column<int>(type: "integer", nullable: false),
					Text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
					AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
					TaggedUserId = table.Column<Guid>(type: "uuid", nullable: true),
					CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_RoundComments", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_RoundComments_MatchResultId_RoundNumber",
				table: "RoundComments",
				columns: new[] { "MatchResultId", "RoundNumber" });
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "RoundComments");
		}
	}
}
