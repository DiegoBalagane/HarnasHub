using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HarnasHub.Infrastructure.Database.Migrations
{
	/// <inheritdoc />
	public partial class AddVoiceRecordings : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "VoiceRecordings",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					ChannelId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
					ChannelName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
					EventId = table.Column<Guid>(type: "uuid", nullable: true),
					LinkedMatchIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
					StartedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
					Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					EndReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
					StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
					EndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
					LastSegmentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
					Gaps = table.Column<List<int>>(type: "integer[]", nullable: false),
					HasQualityIssues = table.Column<bool>(type: "boolean", nullable: false),
					KeepForever = table.Column<bool>(type: "boolean", nullable: false),
					NoticeMessageId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_VoiceRecordings", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "VoiceSpeakers",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					DiscordId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
					DiscordName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
					Alias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
					UserId = table.Column<Guid>(type: "uuid", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_VoiceSpeakers", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "VoiceTracks",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uuid", nullable: false),
					RecordingId = table.Column<Guid>(type: "uuid", nullable: false),
					SpeakerId = table.Column<Guid>(type: "uuid", nullable: false),
					UserId = table.Column<Guid>(type: "uuid", nullable: true),
					Alias = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
					ObjectKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
					SizeBytes = table.Column<long>(type: "bigint", nullable: false),
					DurationMs = table.Column<int>(type: "integer", nullable: false),
					Speech = table.Column<List<int>>(type: "integer[]", nullable: false),
					Packets = table.Column<int>(type: "integer", nullable: false),
					LostPackets = table.Column<int>(type: "integer", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_VoiceTracks", x => x.Id);
					table.ForeignKey(
						name: "FK_VoiceTracks_VoiceRecordings_RecordingId",
						column: x => x.RecordingId,
						principalTable: "VoiceRecordings",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_VoiceTracks_VoiceSpeakers_SpeakerId",
						column: x => x.SpeakerId,
						principalTable: "VoiceSpeakers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Restrict);
				});

			migrationBuilder.CreateIndex(
				name: "IX_VoiceRecordings_EventId",
				table: "VoiceRecordings",
				column: "EventId");

			migrationBuilder.CreateIndex(
				name: "IX_VoiceRecordings_StartedAtUtc",
				table: "VoiceRecordings",
				column: "StartedAtUtc");

			migrationBuilder.CreateIndex(
				name: "IX_VoiceSpeakers_DiscordId",
				table: "VoiceSpeakers",
				column: "DiscordId",
				unique: true);

			migrationBuilder.CreateIndex(
				name: "IX_VoiceTracks_RecordingId_SpeakerId",
				table: "VoiceTracks",
				columns: new[] { "RecordingId", "SpeakerId" },
				unique: true);

			migrationBuilder.CreateIndex(
				name: "IX_VoiceTracks_SpeakerId",
				table: "VoiceTracks",
				column: "SpeakerId");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "VoiceTracks");

			migrationBuilder.DropTable(
				name: "VoiceRecordings");

			migrationBuilder.DropTable(
				name: "VoiceSpeakers");
		}
	}
}
