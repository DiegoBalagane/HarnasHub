using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <summary>Tactics become five players and a list of steps. Every existing tactic gets one step holding all of its
	/// points, unchanged; nothing is guessed. Rolling back keeps the points and drops everything else the steps held.</summary>
	public partial class AddTacticSteps : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "TacticPlayers",
				columns: table => new
				{
					TacticId = table.Column<Guid>(type: "uuid", nullable: false),
					Slot = table.Column<int>(type: "integer", nullable: false),
					Label = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
					Task = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
					AssignedUserId = table.Column<Guid>(type: "uuid", nullable: true),
					AssignedRole = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TacticPlayers", x => new { x.TacticId, x.Slot });
					table.ForeignKey(
						name: "FK_TacticPlayers_Tactics_TacticId",
						column: x => x.TacticId,
						principalTable: "Tactics",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "TacticSteps",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					TacticId = table.Column<Guid>(type: "uuid", nullable: false),
					Order = table.Column<int>(type: "integer", nullable: false),
					Phase = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Second = table.Column<int>(type: "integer", nullable: true),
					Title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
					Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
					BombX = table.Column<float>(type: "real", nullable: true),
					BombY = table.Column<float>(type: "real", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TacticSteps", x => x.Id);
					table.ForeignKey(
						name: "FK_TacticSteps_Tactics_TacticId",
						column: x => x.TacticId,
						principalTable: "Tactics",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "TacticStepPositions",
				columns: table => new
				{
					StepId = table.Column<Guid>(type: "uuid", nullable: false),
					Slot = table.Column<int>(type: "integer", nullable: false),
					X = table.Column<float>(type: "real", nullable: false),
					Y = table.Column<float>(type: "real", nullable: false),
					Path = table.Column<List<float>>(type: "real[]", nullable: false),
					IsRotation = table.Column<bool>(type: "boolean", nullable: false),
					Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TacticStepPositions", x => new { x.StepId, x.Slot });
					table.ForeignKey(
						name: "FK_TacticStepPositions_TacticSteps_StepId",
						column: x => x.StepId,
						principalTable: "TacticSteps",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "TacticThrows",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					StepId = table.Column<Guid>(type: "uuid", nullable: false),
					Order = table.Column<int>(type: "integer", nullable: false),
					Slot = table.Column<int>(type: "integer", nullable: true),
					Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					ThrowX = table.Column<float>(type: "real", nullable: true),
					ThrowY = table.Column<float>(type: "real", nullable: true),
					LandX = table.Column<float>(type: "real", nullable: false),
					LandY = table.Column<float>(type: "real", nullable: false),
					Second = table.Column<float>(type: "real", nullable: true),
					Purpose = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
					NadeEntryId = table.Column<Guid>(type: "uuid", nullable: true),
					Lineup_X = table.Column<float>(type: "real", nullable: true),
					Lineup_Y = table.Column<float>(type: "real", nullable: true),
					Lineup_Z = table.Column<float>(type: "real", nullable: true),
					Lineup_Pitch = table.Column<float>(type: "real", nullable: true),
					Lineup_Yaw = table.Column<float>(type: "real", nullable: true),
					Lineup_Movement = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					Lineup_Crouched = table.Column<bool>(type: "boolean", nullable: true),
					Lineup_ApproachX = table.Column<float>(type: "real", nullable: true),
					Lineup_ApproachY = table.Column<float>(type: "real", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TacticThrows", x => x.Id);
					table.ForeignKey(
						name: "FK_TacticThrows_TacticSteps_StepId",
						column: x => x.StepId,
						principalTable: "TacticSteps",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateIndex(
				name: "IX_TacticSteps_TacticId",
				table: "TacticSteps",
				column: "TacticId");

			migrationBuilder.CreateIndex(
				name: "IX_TacticThrows_StepId",
				table: "TacticThrows",
				column: "StepId");

			migrationBuilder.AddColumn<Guid>(
				name: "StepId",
				table: "TacticPoints",
				type: "uuid",
				nullable: true);

			migrationBuilder.Sql("""
				INSERT INTO "TacticPlayers" ("TacticId", "Slot", "Label")
				SELECT t."Id", n, 'Gracz ' || n FROM "Tactics" t CROSS JOIN generate_series(1, 5) AS n;
				""");

			migrationBuilder.Sql("""
				INSERT INTO "TacticSteps" ("Id", "TacticId", "Order", "Phase", "Title")
				SELECT gen_random_uuid(), t."Id", 0, 'Other', 'Cała taktyka' FROM "Tactics" t;
				""");

			migrationBuilder.Sql("""
				UPDATE "TacticPoints" p SET "StepId" = s."Id" FROM "TacticSteps" s WHERE s."TacticId" = p."TacticId";
				""");

			migrationBuilder.DropForeignKey(
				name: "FK_TacticPoints_Tactics_TacticId",
				table: "TacticPoints");

			migrationBuilder.DropIndex(
				name: "IX_TacticPoints_TacticId",
				table: "TacticPoints");

			migrationBuilder.DropColumn(
				name: "TacticId",
				table: "TacticPoints");

			migrationBuilder.AlterColumn<Guid>(
				name: "StepId",
				table: "TacticPoints",
				type: "uuid",
				nullable: false,
				oldClrType: typeof(Guid),
				oldType: "uuid",
				oldNullable: true);

			migrationBuilder.CreateIndex(
				name: "IX_TacticPoints_StepId",
				table: "TacticPoints",
				column: "StepId");

			migrationBuilder.AddForeignKey(
				name: "FK_TacticPoints_TacticSteps_StepId",
				table: "TacticPoints",
				column: "StepId",
				principalTable: "TacticSteps",
				principalColumn: "Id",
				onDelete: ReferentialAction.Cascade);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.AddColumn<Guid>(
				name: "TacticId",
				table: "TacticPoints",
				type: "uuid",
				nullable: true);

			migrationBuilder.Sql("""
				UPDATE "TacticPoints" p SET "TacticId" = s."TacticId" FROM "TacticSteps" s WHERE s."Id" = p."StepId";
				""");

			migrationBuilder.DropForeignKey(
				name: "FK_TacticPoints_TacticSteps_StepId",
				table: "TacticPoints");

			migrationBuilder.DropIndex(
				name: "IX_TacticPoints_StepId",
				table: "TacticPoints");

			migrationBuilder.DropColumn(
				name: "StepId",
				table: "TacticPoints");

			migrationBuilder.AlterColumn<Guid>(
				name: "TacticId",
				table: "TacticPoints",
				type: "uuid",
				nullable: false,
				oldClrType: typeof(Guid),
				oldType: "uuid",
				oldNullable: true);

			migrationBuilder.CreateIndex(
				name: "IX_TacticPoints_TacticId",
				table: "TacticPoints",
				column: "TacticId");

			migrationBuilder.AddForeignKey(
				name: "FK_TacticPoints_Tactics_TacticId",
				table: "TacticPoints",
				column: "TacticId",
				principalTable: "Tactics",
				principalColumn: "Id",
				onDelete: ReferentialAction.Cascade);

			migrationBuilder.DropTable(
				name: "TacticPlayers");

			migrationBuilder.DropTable(
				name: "TacticStepPositions");

			migrationBuilder.DropTable(
				name: "TacticThrows");

			migrationBuilder.DropTable(
				name: "TacticSteps");
		}
	}
}
