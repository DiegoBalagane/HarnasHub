using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddEventSeriesAndFeedVersion : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<int>(
				name: "CalendarFeedVersion",
				table: "Users",
				type: "integer",
				nullable: false,
				defaultValue: 0);

			migrationBuilder.AddColumn<Guid>(
				name: "SeriesId",
				table: "Events",
				type: "uuid",
				nullable: true);

			migrationBuilder.CreateIndex(
				name: "IX_Events_SeriesId",
				table: "Events",
				column: "SeriesId");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropIndex(
				name: "IX_Events_SeriesId",
				table: "Events");

			migrationBuilder.DropColumn(
				name: "CalendarFeedVersion",
				table: "Users");

			migrationBuilder.DropColumn(
				name: "SeriesId",
				table: "Events");
		}
	}
}
