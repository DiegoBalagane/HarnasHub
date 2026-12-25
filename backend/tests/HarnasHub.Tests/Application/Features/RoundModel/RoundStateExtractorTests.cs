#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;
using static HarnasHub.Tests.Application.Features.RoundModel.RoundTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundModel;

public class RoundStateExtractorTests
{
	[Fact]
	public void Extract_StartStateDescribesBothTeams()
	{
		var round = Assert.Single(RoundStateExtractor.Extract(Timeline()));

		var state = Assert.Single(round.Moments).State;
		Assert.True(round.TerroristsWon);
		Assert.Equal((5, 5, 20000, 15000), (state.TAlive, state.CtAlive, state.TEquipment, state.CtEquipment));
		Assert.Equal((5, 0, 5, 500, 500), (state.THelmets, state.CtHelmets, state.CtDefusers, state.THealth, state.CtHealth));
		Assert.Equal((MapName.Mirage, BuyType.Full, BuyType.Force), (state.Map!.Value, state.TBuy, state.CtBuy));
	}

	[Fact]
	public void Extract_IgnoresEverythingAfterTheRoundEnd()
	{
		var timeline = Timeline(rounds: [Round(plant: 101f)], kills: [Kill(1, 20f), Kill(6, 100.5f)]);

		var moments = Assert.Single(RoundStateExtractor.Extract(timeline)).Moments;

		Assert.Equal([RoundMomentKind.Start, RoundMomentKind.Kill], moments.Select(m => m.Kind));
		Assert.False(moments[^1].State.BombPlanted);
	}

	[Fact]
	public void Extract_LaterEventsDoNotChangeEarlierStates()
	{
		var early = Timeline(kills: [Kill(1, 20f)]);
		var full = Timeline(rounds: [Round(plant: 60f)], kills: [Kill(1, 20f), Kill(6, 30f), Kill(2, 70f)]);

		var expected = RoundStateExtractor.Extract(early)[0].Moments.Select(m => m.State);
		var actual = RoundStateExtractor.Extract(full)[0].Moments.Take(2).Select(m => m.State);

		Assert.Equal(expected, actual);
	}

	[Fact]
	public void Extract_BombPlantAddsAMomentAndTimesTheBomb()
	{
		var timeline = Timeline(rounds: [Round(plant: 40f)], kills: [Kill(6, 30f), Kill(7, 52f)]);

		var moments = RoundStateExtractor.Extract(timeline)[0].Moments;

		Assert.Equal([RoundMomentKind.Start, RoundMomentKind.Kill, RoundMomentKind.BombPlant, RoundMomentKind.Kill], moments.Select(m => m.Kind));
		Assert.Equal([null, null, 0f, 12f], moments.Select(m => m.State.SecondsSincePlant));
	}

	[Fact]
	public void Extract_FollowsTheSideSwap()
	{
		var timeline = Timeline(rounds: [Round(14, MapSide.CT, teamAOnT: false)], kills: [Kill(1, 10f, 14)]);

		var round = RoundStateExtractor.Extract(timeline)[0];

		var last = round.Moments[^1].State;
		Assert.False(round.TerroristsWon);
		Assert.Equal((5, 4, 15000, 16000), (last.TAlive, last.CtAlive, last.TEquipment, last.CtEquipment));
	}

	[Fact]
	public void Extract_DropsAnExtraPersonWhoNeverPlayed()
	{
		var round = Round() with { TerroristSteamIds = [.. TeamA, 99] };
		var tracks = TeamA.Concat(TeamB).Select(id => Track(id, 0, [100])).ToList();

		var extracted = RoundStateExtractor.Extract(Timeline([round], tracks: tracks));

		Assert.Equal(5, Assert.Single(extracted).Moments[0].State.TAlive);
	}

	[Fact]
	public void Extract_SkipsRoundsItCannotUse()
	{
		var shortEconomy = new DemoRoundEconomy(2, Economy().Players.Take(9).ToList());

		Assert.Empty(RoundStateExtractor.Extract(Timeline(economy: [])));
		Assert.Empty(RoundStateExtractor.Extract(Timeline(economy: [shortEconomy])));
		Assert.Empty(RoundStateExtractor.Extract(Timeline([Round(winner: null)])));
		Assert.Empty(RoundStateExtractor.Extract(Timeline([Round() with { EndReason = DemoRoundEndReason.Surrender }])));
		Assert.Empty(RoundStateExtractor.Extract(Timeline([Round() with { TerroristSteamIds = TeamA.Take(4).ToList() }])));
		Assert.Empty(RoundStateExtractor.Extract(Timeline(tracks: [])));
	}

	[Fact]
	public void Extract_TakesHealthOnlyFromSamplesAlreadyTaken()
	{
		var tracks = TeamB.Select(id => Track(id, 0, [100]))
			.Concat(TeamA.Skip(1).Select(id => Track(id, 0, [100])))
			.Append(Track(1, 0, [100, 70, 40, 10]))
			.ToList();
		var timeline = Timeline(kills: [Kill(6, 2f), Kill(7, 2.5f)], tracks: tracks);

		var moments = RoundStateExtractor.Extract(timeline)[0].Moments;

		// At 2.0 s the sample of second 2 is not taken yet; at 2.5 s it is.
		Assert.Equal([500, 470, 440], moments.Select(m => m.State.THealth));
	}

	[Fact]
	public void Extract_MarksStatesTheRulesAlreadyDecide()
	{
		var timeline = Timeline(kills: TeamB.Select((id, i) => Kill(id, 10f + i)).ToList());

		var states = RoundStateExtractor.Extract(timeline)[0].Moments.Select(m => m.State).ToList();

		Assert.All(states.SkipLast(1), s => Assert.Null(s.DecidedTerroristWin));
		Assert.True(states[^1].DecidedTerroristWin);
		Assert.False((states[0] with { TAlive = 0 }).DecidedTerroristWin);
		Assert.Null((states[0] with { TAlive = 0, SecondsSincePlant = 5f }).DecidedTerroristWin);
	}

	[Fact]
	public void Extract_IsUnchangedByNamesAndSteamIds()
	{
		var timeline = Timeline(rounds: [Round(plant: 40f)], kills: [Kill(1, 20f), Kill(6, 50f)]);
		long Move(long id) => id + 1000;
		var renamed = timeline with
		{
			Rounds = timeline.Rounds.Select(r => r with
			{
				TerroristSteamIds = r.TerroristSteamIds.Select(Move).ToList(),
				CounterTerroristSteamIds = r.CounterTerroristSteamIds.Select(Move).ToList()
			}).ToList(),
			Economy = timeline.Economy.Select(e => e with { Players = e.Players.Select(p => p with { SteamId64 = Move(p.SteamId64), Name = "x" }).ToList() }).ToList(),
			Kills = timeline.Kills.Select(k => k with { Victim = k.Victim with { SteamId64 = Move(k.Victim.SteamId64), Name = "y" } }).ToList(),
			Positions = timeline.Positions.Select(t => t with { SteamId64 = Move(t.SteamId64) }).ToList()
		};

		var expected = RoundStateExtractor.Extract(timeline)[0].Moments.Select(m => RoundFeatures.Create(m.State));
		var actual = RoundStateExtractor.Extract(renamed)[0].Moments.Select(m => RoundFeatures.Create(m.State));

		Assert.Equal(expected, actual);
	}

	[Fact]
	public void Features_AreTheVersionedListWithoutIdentityOrRoundNumber()
	{
		// Changing this list or the state's fields must come with a new RoundFeatures.Version.
		Assert.Equal(1, RoundFeatures.Version);
		Assert.Equal(
		[
			"tAlive", "ctAlive", "aliveDiff", "tEquipment", "ctEquipment", "equipmentDiff", "tHelmets", "ctHelmets", "ctDefusers",
			"tHealth", "ctHealth", "time", "planted", "sincePlant", "plantedAliveDiff", "plantedCtAlive", "plantedCtDefusers",
			"unplantedTime", "aliveEquipmentDiff", "mapDust2", "mapMirage", "mapInferno", "mapNuke", "mapAncient", "mapAnubis", "mapCache"
		], RoundFeatures.Names);
		Assert.Equal(
			["BombPlanted", "CtAlive", "CtBuy", "CtDefusers", "CtEquipment", "CtHealth", "CtHelmets", "DecidedTerroristWin", "Map",
				"SecondsIntoRound", "SecondsSincePlant", "TAlive", "TBuy", "TEquipment", "THealth", "THelmets"],
			typeof(RoundState).GetProperties().Select(p => p.Name).Order(StringComparer.Ordinal));
	}
}
