using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddTrainingAgenda : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "TrainingAgendaItems",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					EventId = table.Column<Guid>(type: "uuid", nullable: false),
					Order = table.Column<int>(type: "integer", nullable: false),
					Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
					TargetId = table.Column<Guid>(type: "uuid", nullable: true),
					RoundNumber = table.Column<int>(type: "integer", nullable: true),
					IsDone = table.Column<bool>(type: "boolean", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_TrainingAgendaItems", x => x.Id);
				});

			migrationBuilder.CreateIndex(
				name: "IX_TrainingAgendaItems_EventId",
				table: "TrainingAgendaItems",
				column: "EventId");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "TrainingAgendaItems");
		}
	}
}
