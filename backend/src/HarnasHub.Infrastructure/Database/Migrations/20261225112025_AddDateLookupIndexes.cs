using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddDateLookupIndexes : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateIndex(
				name: "IX_Vacations_EndDate",
				table: "Vacations",
				column: "EndDate");

			migrationBuilder.CreateIndex(
				name: "IX_PlayerAvailabilityDays_Date",
				table: "PlayerAvailabilityDays",
				column: "Date");

			migrationBuilder.CreateIndex(
				name: "IX_AttendanceIncidents_OccurredOn",
				table: "AttendanceIncidents",
				column: "OccurredOn");

			migrationBuilder.CreateIndex(
				name: "IX_AnalysisBoards_UpdatedAtUtc",
				table: "AnalysisBoards",
				column: "UpdatedAtUtc");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropIndex(
				name: "IX_Vacations_EndDate",
				table: "Vacations");

			migrationBuilder.DropIndex(
				name: "IX_PlayerAvailabilityDays_Date",
				table: "PlayerAvailabilityDays");

			migrationBuilder.DropIndex(
				name: "IX_AttendanceIncidents_OccurredOn",
				table: "AttendanceIncidents");

			migrationBuilder.DropIndex(
				name: "IX_AnalysisBoards_UpdatedAtUtc",
				table: "AnalysisBoards");
		}
	}
}
