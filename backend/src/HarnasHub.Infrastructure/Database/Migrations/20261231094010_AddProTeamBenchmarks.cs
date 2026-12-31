using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <summary>Team measures of pro demos and the values computed from them. Only adds.</summary>
	public partial class AddProTeamBenchmarks : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<string>(
				name: "TeamStatsJson",
				table: "TrainingDemos",
				type: "text",
				nullable: true);

			migrationBuilder.AddColumn<int>(
				name: "TeamStatsVersion",
				table: "TrainingDemos",
				type: "integer",
				nullable: true);

			migrationBuilder.CreateTable(
				name: "ProTeamBenchmarks",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MapName = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					Side = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
					Measure = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
					Variant = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
					Demos = table.Column<int>(type: "integer", nullable: false),
					Series = table.Column<int>(type: "integer", nullable: false),
					Observations = table.Column<int>(type: "integer", nullable: false),
					Numerator = table.Column<int>(type: "integer", nullable: false),
					Samples = table.Column<int>(type: "integer", nullable: false),
					Value = table.Column<double>(type: "double precision", nullable: false),
					Low = table.Column<double>(type: "double precision", nullable: true),
					High = table.Column<double>(type: "double precision", nullable: true),
					SmallSample = table.Column<bool>(type: "boolean", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_ProTeamBenchmarks", x => x.Id);
				});
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "ProTeamBenchmarks");

			migrationBuilder.DropColumn(
				name: "TeamStatsJson",
				table: "TrainingDemos");

			migrationBuilder.DropColumn(
				name: "TeamStatsVersion",
				table: "TrainingDemos");
		}
	}
}
