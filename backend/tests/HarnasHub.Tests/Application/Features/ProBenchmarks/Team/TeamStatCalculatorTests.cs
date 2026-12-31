#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.ProBenchmarks.Shared.Team;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Application.Features.Tactics;
using static HarnasHub.Tests.Application.Features.MatchAnalysis.MatchTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.ProBenchmarks.Team;

/// <summary>Team measures of hand-made timelines. Team A (1, 2) starts on T.</summary>
public class TeamStatCalculatorTests
{
	#region Private Fields

	private static readonly HashSet<long> TeamA = [.. DemoTimelineFactory.TeamA];

	#endregion

	#region Public Methods

	[Fact]
	public void Should_follow_the_team_over_the_side_switch()
	{
		var timeline = Timeline(
			[Round(2, MapSide.T), Round(14, MapSide.T, teamAOnT: false)],
			[Economy(2, 5000, 5000), Economy(14, 5000, 5000, teamAOnT: false)]);

		var fullBuys = TeamStatCalculator.Compute(timeline, TeamA).Where(e => e.Measure == TeamMeasures.FullBuy).ToList();

		Assert.Equal([(MapSide.T, 2, 1d), (MapSide.CT, 14, 0d)], fullBuys.Select(e => (e.Side, e.RoundNumber, e.Value)));
	}

	[Fact]
	public void Should_never_count_a_bot_as_part_of_a_team()
	{
		var round = Round(2, MapSide.T) with { TerroristSteamIds = [1, 0] };
		var timeline = Timeline([round]);

		var (first, second) = TeamStatCalculator.Teams(timeline);

		Assert.Equal([1L], first);
		Assert.Equal([3L, 4L], second.Order());
		Assert.Empty(TeamStatCalculator.Compute(timeline, new HashSet<long> { 0 }));
	}

	[Fact]
	public void Should_say_nothing_about_the_site_without_a_plant()
	{
		var events = TeamStatCalculator.Compute(Timeline([Round(2, MapSide.T)]), TeamA);

		Assert.Equal(0d, Assert.Single(events, e => e.Measure == TeamMeasures.PlantRate).Value);
		Assert.DoesNotContain(events, e => e.Measure is TeamMeasures.AfterPlant or TeamMeasures.PlantTime
			or TeamMeasures.PlantSite or TeamMeasures.EntryTime);
	}

	[Fact]
	public void Should_skip_what_an_older_parser_did_not_record()
	{
		// No positions, no utility damage and no grenades in the victim's pocket.
		var timeline = Timeline(
			[Round(2, MapSide.CT, plantSite: DemoBombSite.A)], [Economy(2, 5000, 5000)], [Kill(2, 3, 1, isOpening: true)]);

		var events = TeamStatCalculator.Compute(timeline, TeamA);

		Assert.Contains(events, e => e.Measure == TeamMeasures.Traded);
		Assert.DoesNotContain(events, e => e.Measure is TeamMeasures.Alone or TeamMeasures.UnusedNades
			or TeamMeasures.NadeDamage or TeamMeasures.CtSetup or TeamMeasures.EntryTime);
	}

	[Fact]
	public void Should_time_the_site_entry_and_count_the_grenades_that_came_with_it()
	{
		// Both T players reach the plant spot in second 10 and the bomb goes down in second 20.
		var site = new DemoPosition(0, 0, 0, null, null);
		var round = Round(2, MapSide.T) with { BombPlant = new DemoBombEvent(20f, 1, "p1", 7, site) };
		var timeline = Timeline([round]) with
		{
			Positions = [Track(1), Track(2)],
			Grenades =
			[
				Smoke(1, seconds: 8f, x: 100),
				Smoke(2, seconds: 40f, x: 100),
				Smoke(3, seconds: 8f, x: 5000)
			]
		};

		var events = TeamStatCalculator.Compute(timeline, TeamA);

		Assert.Equal(10d, Assert.Single(events, e => e.Measure == TeamMeasures.EntryTime).Value);
		Assert.Equal(1d, Assert.Single(events, e => e.Measure == TeamMeasures.EntrySmokes).Value);
	}

	[Fact]
	public void Should_store_two_teams_without_any_player()
	{
		var timeline = Timeline([Round(2, MapSide.T)], [Economy(2, 5000, 5000)]);

		var stats = TeamStatsJson.Deserialize(TeamStatsJson.Serialize(timeline));

		Assert.Equal([1, 2], stats.Where(s => s.Measure == TeamMeasures.FullBuy).Select(s => s.Team).Order());
		Assert.DoesNotContain("p1", TeamStatsJson.Serialize(timeline));
	}

	#endregion

	#region Private Methods

	// Far from the site for ten seconds, then on it.
	private static DemoPlayerTrack Track(long player)
	{
		var seconds = Enumerable.Range(0, 21).ToList();
		return new DemoPlayerTrack(2, player, MapSide.T, 0,
			seconds.SelectMany(s => new[] { s < 10 ? 5000 : 0, 0, 0 }).ToList(), null,
			seconds.Select(_ => 100).ToList(), seconds.Select(_ => "").ToList());
	}

	private static DemoGrenade Smoke(int id, float seconds, float x) => new(
		id, 2, DemoGrenadeType.Smoke, 1, "p1", MapSide.T, seconds,
		new DemoPosition(0, 0, 0, null, null), new DemoPosition(x, 0, 0, null, null));

	#endregion
}
