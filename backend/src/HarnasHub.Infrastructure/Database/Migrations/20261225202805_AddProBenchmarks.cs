using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddProBenchmarks : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<string>(
				name: "PlayerMetricsJson",
				table: "TrainingDemos",
				type: "text",
				nullable: true);

			migrationBuilder.CreateTable(
				name: "ProBenchmarks",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MapName = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					Side = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
					Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					MetricId = table.Column<int>(type: "integer", nullable: false),
					Variant = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
					Median = table.Column<double>(type: "double precision", nullable: true),
					Percentile25 = table.Column<double>(type: "double precision", nullable: true),
					Percentile75 = table.Column<double>(type: "double precision", nullable: true),
					Players = table.Column<int>(type: "integer", nullable: false),
					PlayersSeen = table.Column<int>(type: "integer", nullable: false),
					Samples = table.Column<int>(type: "integer", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_ProBenchmarks", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "ProPlayerRoles",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					PlayerKey = table.Column<long>(type: "bigint", nullable: false),
					Scope = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_ProPlayerRoles", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_ProPlayerRoles_PlayerKey_Scope",
				table: "ProPlayerRoles",
				columns: new[] { "PlayerKey", "Scope" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "ProBenchmarks");

			migrationBuilder.DropTable(
				name: "ProPlayerRoles");

			migrationBuilder.DropColumn(
				name: "PlayerMetricsJson",
				table: "TrainingDemos");
		}
	}
}
