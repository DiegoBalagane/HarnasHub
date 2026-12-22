using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerMatchMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerMatchMetrics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchResultId = table.Column<Guid>(type: "uuid", nullable: false),
                    SteamId64 = table.Column<long>(type: "bigint", nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false),
                    MetricId = table.Column<int>(type: "integer", nullable: false),
                    Variant = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Numerator = table.Column<int>(type: "integer", nullable: false),
                    SampleSize = table.Column<int>(type: "integer", nullable: false),
                    Collected = table.Column<bool>(type: "boolean", nullable: false),
                    ZoneCountsJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerMatchMetrics", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerMatchMetrics_MatchResultId_SteamId64_Side_MetricId_Va~",
                table: "PlayerMatchMetrics",
                columns: new[] { "MatchResultId", "SteamId64", "Side", "MetricId", "Variant" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerMatchMetrics_SteamId64",
                table: "PlayerMatchMetrics",
                column: "SteamId64");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerMatchMetrics");
        }
    }
}
