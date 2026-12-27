using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddTacticPointAssignment : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<string>(
				name: "AssignedRole",
				table: "TacticPoints",
				type: "character varying(20)",
				maxLength: 20,
				nullable: true);

			migrationBuilder.AddColumn<Guid>(
				name: "AssignedUserId",
				table: "TacticPoints",
				type: "uuid",
				nullable: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropColumn(
				name: "AssignedRole",
				table: "TacticPoints");

			migrationBuilder.DropColumn(
				name: "AssignedUserId",
				table: "TacticPoints");
		}
	}
}
