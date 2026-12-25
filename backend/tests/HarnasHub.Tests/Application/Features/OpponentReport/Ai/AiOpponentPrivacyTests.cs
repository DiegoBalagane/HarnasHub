#region Usings

using System.Text.RegularExpressions;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.GenerateOpponentAiSummary;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Ai;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static HarnasHub.Tests.Application.Features.OpponentReport.OpponentTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.OpponentReport.Ai;

/// <summary>Nothing that identifies the opponent or a player may reach the model: the real handler runs over a database full
/// of distinctive names, ids and notes, and the message built from what it passed to the generator is searched for them.</summary>
public partial class AiOpponentPrivacyTests
{
	#region Private Fields

	private const string Opponent = "Zzqx Rivals";

	private static readonly long[] TheirIds = [76561190000000111, 76561190000000222, 76561190000000333, 76561190000000444, 76561190000000555];

	private static readonly long[] OurIds = [76561190000000666, 76561190000000777, 76561190000000888, 76561190000000999, 76561190000001000];

	private static readonly string[] Markers =
	[
		"Zzqx", "Rivals", "xXnickMarkerXx", "uploadNickMarker", "faceitNickMarker", "noteMarker", "matchNotesMarker",
		"demo-url-marker", "de_rawmarker", "filename-marker", "7656119"
	];

	#endregion

	#region Public Methods

	[Fact]
	public async Task Nothing_identifying_reaches_the_model_and_ids_come_from_a_closed_vocabulary()
	{
		await using var dbContext = TestApplicationDbContext.Create();
		var storage = new TestFileStorage();
		await SeedAsync(dbContext, storage);
		var generator = new TestInsightGenerator();

		var result = await new GenerateOpponentAiSummaryHandler(
				dbContext, storage, generator, NullLogger<GenerateOpponentAiSummaryHandler>.Instance)
			.Handle(new GenerateOpponentAiSummaryCommand(Opponent), CancellationToken.None);

		Assert.False(result.IsError);
		var input = Assert.Single(generator.OpponentInputs);
		Assert.NotEmpty(input.Metrics);
		var message = ClaudeOpponentPrompt.UserMessage(input);
		Assert.All(Markers, marker => Assert.DoesNotContain(marker, message, StringComparison.OrdinalIgnoreCase));
		Assert.All(input.Metrics, metric => Assert.Matches(MetricId(), metric.Id));
	}

	#endregion

	#region Private Methods

	[GeneratedRegex(
		@"^((Mirage|Ancient|Anubis|Cache|Nuke|Dust2|Inferno):" +
		@"(T:((Target|PistolTarget):(A|B|Mid)|Timing:(Fast|Mid|Late)|Grenade:(Smoke|Flash|HighExplosive|Molotov|Incendiary|Decoy):(A|B|Mid))" +
		@"|CT:(Setup:\dA-\dM-\dB|(Stack|AwpArea):(A|B|Mid)|EarlyKill|Retake|Save|RetakeWon))" +
		@"|Economy:(Buy|AfterLostPistol):(Pistol|Eco|SemiEco|Force|Full))$")]
	private static partial Regex MetricId();

	/// <summary>One of our matches and one uploaded demo, both with identifying data everywhere it can be.</summary>
	private static async Task SeedAsync(TestApplicationDbContext dbContext, TestFileStorage storage)
	{
		var rounds = Enumerable.Range(1, 10)
			.Select(n => new DemoTimelineRound(
				n, 0f, 15f, 130f, MapSide.T, DemoRoundEndReason.Elimination, TheirIds, OurIds, Plant(DemoBombSite.B, 90f), null))
			.ToList();
		var kills = rounds
			.Select(r => new DemoKill(r.Number, 20f,
				new DemoKillParticipant(TheirIds[0], "xXnickMarkerXx", MapSide.T, At(SiteB)),
				new DemoKillParticipant(OurIds[0], "ourNick", MapSide.CT, At(SiteB)),
				null, "ak47", false, false, false, false, false, false, true, false))
			.ToList();
		var timeline = new DemoTimeline("de_rawmarker", MapName.Mirage, true, null, rounds, []) { Kills = kills };

		var match = await OpponentMatchRows.SeedMatchAsync(dbContext, storage, timeline, OurIds, Opponent);
		var stored = dbContext.MatchResults.Single(r => r.Id == match.Id);
		stored.Notes = "matchNotesMarker";
		stored.DemoUrl = "https://example.com/demo-url-marker/filename-marker.dem";

		var facts = Facts(
			Enumerable.Range(2, 8).Select(n => TRound(n, MapArea.A, 30f)),
			TheirIds.Select(id => new OpponentPlayerFacts(id, "uploadNickMarker", 8, 3, 1, 0, 0, 0, 0)));
		var row = OpponentDemoRows.Row(facts, opponentKey: "zzqx rivals", map: MapName.Ancient);
		row.RawMapName = "de_rawmarker";
		row.TimelineObjectKey = "opponents/zzqx-rivals/filename-marker.json.gz";
		row.OpponentSteamIds = [.. TheirIds];
		dbContext.OpponentDemoAnalyses.Add(row);

		dbContext.OpponentNotes.Add(new OpponentNote { Id = Guid.NewGuid(), OpponentName = Opponent, Content = "noteMarker" });
		dbContext.FaceitPlayers.Add(new FaceitPlayer { Id = "f1", Nickname = "faceitNickMarker", SteamId64 = TheirIds[1].ToString() });
		await dbContext.SaveChangesAsync(CancellationToken.None);
	}

	#endregion
}
