using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddMatchInsightRatings : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "MatchInsightRatings",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MatchResultId = table.Column<Guid>(type: "uuid", nullable: false),
					InsightCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
					Verdict = table.Column<int>(type: "integer", nullable: true),
					Importance = table.Column<int>(type: "integer", nullable: true),
					Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
					RulesVersion = table.Column<int>(type: "integer", nullable: false),
					InsightTone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
					InsightTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
					InsightDetail = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
					InsightSampleSize = table.Column<int>(type: "integer", nullable: true),
					RatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
					UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_MatchInsightRatings", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_MatchInsightRatings_MatchResultId_RatedByUserId_InsightCode",
				table: "MatchInsightRatings",
				columns: new[] { "MatchResultId", "RatedByUserId", "InsightCode" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "MatchInsightRatings");
		}
	}
}
