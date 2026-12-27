using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddReadReceipts : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "ReadReceipts",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					TargetId = table.Column<Guid>(type: "uuid", nullable: false),
					UserId = table.Column<Guid>(type: "uuid", nullable: false),
					ReadAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_ReadReceipts", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_ReadReceipts_Kind_TargetId_UserId",
				table: "ReadReceipts",
				columns: new[] { "Kind", "TargetId", "UserId" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "ReadReceipts");
		}
	}
}
