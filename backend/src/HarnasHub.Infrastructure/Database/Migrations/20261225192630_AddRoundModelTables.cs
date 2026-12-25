using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddRoundModelTables : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "RoundModelVersions",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					Number = table.Column<int>(type: "integer", nullable: false),
					FeatureVersion = table.Column<int>(type: "integer", nullable: false),
					CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
					CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					ModelJson = table.Column<string>(type: "text", nullable: true),
					EvaluationJson = table.Column<string>(type: "text", nullable: false),
					SplitJson = table.Column<string>(type: "text", nullable: false),
					DemoCount = table.Column<int>(type: "integer", nullable: false),
					MatchCount = table.Column<int>(type: "integer", nullable: false),
					RoundCount = table.Column<int>(type: "integer", nullable: false),
					OwnMatchCount = table.Column<int>(type: "integer", nullable: false),
					Passed = table.Column<bool>(type: "boolean", nullable: false),
					IsActive = table.Column<bool>(type: "boolean", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_RoundModelVersions", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "TrainingDemos",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					MapName = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					RawMapName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
					RoundsCount = table.Column<int>(type: "integer", nullable: false),
					PlayedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
					Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
					TimelineObjectKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
					ParserVersion = table.Column<int>(type: "integer", nullable: false),
					ContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
					GameSignature = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
					SeriesKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
					CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TrainingDemos", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_RoundModelVersions_IsActive",
				table: "RoundModelVersions",
				column: "IsActive",
				unique: true,
				filter: "\"IsActive\"");

			migrationBuilder.CreateIndex(
				name: "IX_RoundModelVersions_Number",
				table: "RoundModelVersions",
				column: "Number",
				unique: true);

			migrationBuilder.CreateIndex(
				name: "IX_TrainingDemos_ContentHash",
				table: "TrainingDemos",
				column: "ContentHash",
				unique: true);

			migrationBuilder.CreateIndex(
				name: "IX_TrainingDemos_GameSignature",
				table: "TrainingDemos",
				column: "GameSignature",
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "RoundModelVersions");

			migrationBuilder.DropTable(
				name: "TrainingDemos");
		}
	}
}
