#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using HarnasHub.Tests.Common;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.AiInsights;

/// <summary>One-round match with recognisable nicks and SteamIDs: our NickAlpha opens on an enemy and is then traded back.</summary>
internal static class AiInsightSeed
{
	internal const long Alpha = 76561190000000001;
	internal const long Bravo = 76561190000000002;
	internal const long Enemy = 76561190000000003;

	internal static readonly long[] OurTeam = [Alpha, Bravo];

	internal static DemoTimeline Timeline() =>
		DemoTimelineFactory.Timeline(
			[DemoTimelineFactory.Round(1, MapSide.T) with { TerroristSteamIds = OurTeam, CounterTerroristSteamIds = [Enemy] }], []) with
		{
			Kills =
			[
				Kill(Alpha, "NickAlpha", MapSide.T, Enemy, "NickEnemy", MapSide.CT, 10f, opening: true),
				Kill(Enemy + 1, "NickOther", MapSide.CT, Alpha, "NickAlpha", MapSide.T, 20f),
				Kill(Bravo, "NickBravo", MapSide.T, Enemy + 1, "NickOther", MapSide.CT, 22f)
			]
		};

	internal static async Task<MatchResult> SeedAsync(TestApplicationDbContext dbContext, TestFileStorage storage, long[]? ourTeam = null)
	{
		var match = MatchTimelineFactory.Result();
		match.Opponent = "SecretRival";
		dbContext.MatchResults.Add(match);
		await dbContext.SaveChangesAsync(CancellationToken.None);
		await MatchTimelineAttacher.AttachAsync(
			dbContext, storage, match.Id, Timeline(), DemoTimelineSerializer.CurrentParserVersion, ourTeam ?? OurTeam, CancellationToken.None);
		return match;
	}

	/// <summary>A finding backed by the player's first metric and first round.</summary>
	internal static AiFindingDraft Backed(AiPlayerInput player, string type = "keep") =>
		new(player.Player, type, "Dobre otwarcie rundy.", [player.Metrics[0].Id], [player.Rounds[0].Round], "medium");

	private static DemoKill Kill(long killer, string killerName, MapSide killerSide, long victim, string victimName, MapSide victimSide,
		float seconds, bool opening = false) =>
		new(1, seconds,
			new DemoKillParticipant(killer, killerName, killerSide, null),
			new DemoKillParticipant(victim, victimName, victimSide, null),
			null, "ak47", false, false, false, false, false, false, opening, false);
}
