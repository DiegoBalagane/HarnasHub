using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddNadeVideo : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<int>(
				name: "VideoDurationMs",
				table: "NadeEntries",
				type: "integer",
				nullable: true);

			migrationBuilder.AddColumn<Guid>(
				name: "VideoId",
				table: "NadeEntries",
				type: "uuid",
				nullable: true);

			migrationBuilder.AddColumn<long>(
				name: "VideoSizeBytes",
				table: "NadeEntries",
				type: "bigint",
				nullable: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropColumn(
				name: "VideoDurationMs",
				table: "NadeEntries");

			migrationBuilder.DropColumn(
				name: "VideoId",
				table: "NadeEntries");

			migrationBuilder.DropColumn(
				name: "VideoSizeBytes",
				table: "NadeEntries");
		}
	}
}
