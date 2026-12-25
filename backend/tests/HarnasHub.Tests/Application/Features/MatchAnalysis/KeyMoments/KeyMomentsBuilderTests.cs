#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.RoundModel.RoundTimelineFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.KeyMoments;

/// <summary>The choice of key moments. Team A (ids 1–5) is us; the fake chance moves 10 points per player of advantage.</summary>
public class KeyMomentsBuilderTests
{
	#region Private Fields

	private static readonly HashSet<long> Us = [.. TeamA];

	#endregion

	#region Public Methods

	[Fact]
	public void Should_keep_three_losses_and_two_gains_with_one_moment_per_round()
	{
		var rounds = Enumerable.Range(1, 8).Select(n => Round(n)).ToList();
		var kills = new List<DemoKill>();
		// Rounds 1–4: we lose players (more in the later ones); rounds 5–7: we get kills. Round 1 also has a gain.
		for (var round = 1; round <= 4; round++)
		{
			for (var i = 0; i < round; i++)
			{
				kills.Add(By(6, i + 1, 10 + i * 10, round));
			}
		}

		kills.Add(By(2, 6, 60, 1));
		for (var round = 5; round <= 7; round++)
		{
			kills.Add(By(1, 6, 10, round));
		}

		var analysis = Build(Timeline(rounds, kills: kills), Linear);

		var losses = analysis.Moments.Where(m => m.Kind == KeyMomentKind.Loss).ToList();
		var gains = analysis.Moments.Where(m => m.Kind == KeyMomentKind.Gain).ToList();
		Assert.Equal(3, losses.Count);
		Assert.Equal(2, gains.Count);
		Assert.Equal(analysis.Moments.Count, analysis.Moments.Select(m => m.RoundNumber).Distinct().Count());
		Assert.Equal(8, analysis.RatedRounds);
	}

	[Fact]
	public void Should_describe_our_loss_on_the_t_side()
	{
		var analysis = Build(Timeline([Round(2)], kills: [By(6, 1, 42, 2)]), Linear);

		var moment = Assert.Single(analysis.Moments);
		Assert.Equal("r2-1", moment.Id);
		Assert.Equal("Runda 2, 0:42: strata zawodnika w 5v5 bez pomszczenia.", moment.Title);
		Assert.Equal("Szansa na rundę spadła z 50% do 40%.", moment.Detail);
	}

	[Fact]
	public void Should_count_the_chance_from_our_side_when_we_play_ct()
	{
		// Us on CT, the T side plants: our chance falls although the T chance rose.
		var timeline = Timeline([Round(13, MapSide.T, teamAOnT: false, plant: 65)]);

		var moment = Assert.Single(Build(timeline, Linear).Moments);

		Assert.Equal(KeyMomentKind.Loss, moment.Kind);
		Assert.Equal("Runda 13, 1:05: podłożenie bomby przez rywali w 5v5.", moment.Title);
		Assert.Equal("Szansa na rundę spadła z 50% do 30%.", moment.Detail);
	}

	[Fact]
	public void Should_follow_us_across_a_side_swap()
	{
		var rounds = new[] { Round(2), Round(13, teamAOnT: false) };

		var analysis = Build(Timeline(rounds, kills: [By(1, 6, 10, 2), By(1, 6, 10, 13)]), Linear);

		Assert.All(analysis.Moments, m => Assert.Equal(KeyMomentKind.Gain, m.Kind));
		Assert.All(analysis.Moments, m => Assert.Equal("Szansa na rundę wzrosła z 50% do 60%.", m.Detail));
	}

	[Theory]
	[InlineData(0.75, MapSide.CT, true)]
	[InlineData(0.74, MapSide.CT, false)]
	[InlineData(0.9, MapSide.T, false)]
	public void Should_list_lost_rounds_that_reached_the_winnable_chance(double chance, MapSide winner, bool listed)
	{
		var analysis = Build(Timeline([Round(2, winner)]), _ => chance);

		Assert.Equal(listed ? [2] : [], analysis.WinnableRounds);
	}

	[Fact]
	public void Should_judge_a_ct_round_by_our_chance_not_the_t_chance()
	{
		var analysis = Build(Timeline([Round(2, MapSide.T, teamAOnT: false)]), _ => 0.1);

		Assert.Equal([2], analysis.WinnableRounds);
	}

	[Fact]
	public void Should_sum_only_our_deaths_nobody_avenged()
	{
		var kills = new[]
		{
			// Avenged within five seconds.
			By(6, 1, 10, 2), By(2, 6, 14, 2),
			// Avenged too late.
			By(7, 2, 30, 2), By(3, 7, 36, 2),
			// A team kill and a death to the world are not tradeable.
			By(3, 4, 50, 2) with { IsTeamKill = true }, Kill(5, 60)
		};

		var analysis = Build(Timeline([Round(2)], kills: kills), Linear);

		var death = Assert.Single(analysis.UntradedDeaths);
		Assert.Equal("r2-3", death.MomentId);
		Assert.Equal(0.1, death.Lost, 6);
		Assert.Equal(
			"Śmierci bez pomszczenia: 1. Łącznie zabrały 10 p.p. szansy (suma ze wszystkich rund).",
			analysis.Without(new HashSet<string>()).UntradedSummary);
	}

	[Fact]
	public void Should_keep_unticked_moments_out_of_the_summaries()
	{
		var rounds = new[] { Round(2, MapSide.CT), Round(3, MapSide.CT) };
		// 80% with five men each, so both lost rounds are also winnable.
		var analysis = Build(Timeline(rounds, kills: [By(6, 1, 10, 2), By(6, 1, 10, 3)]), s => Linear(s) + 0.3);

		var content = analysis.Without(new HashSet<string> { "r2-1" });

		Assert.Equal([2, 3], analysis.WinnableRounds);
		Assert.Equal(["r3-1"], content.Moments.Select(m => m.Id));
		Assert.Equal([3], content.WinnableRounds);
		Assert.StartsWith("Śmierci bez pomszczenia: 1. Łącznie zabrały 10 p.p.", content.UntradedSummary);
		Assert.Null(analysis.Without(new HashSet<string> { "r2-1", "r3-1" }).UntradedSummary);
	}

	#endregion

	#region Private Methods

	private static double Linear(RoundState state) =>
		0.5 + 0.1 * (state.TAlive - state.CtAlive) + (state.BombPlanted ? 0.2 : 0);

	private static KeyMomentsAnalysis Build(DemoTimeline timeline, Func<RoundState, double> chance) =>
		KeyMomentsBuilder.Build(timeline, Us, chance);

	private static DemoKill By(long killer, long victim, float second, int round) =>
		Kill(victim, second, round) with { Killer = Participant(killer, round), Victim = Participant(victim, round) };

	// Team A is on CT from round 13 in these tests, as in the Round(13, teamAOnT: false) fixtures.
	private static DemoKillParticipant Participant(long id, int round) =>
		new(id, $"p{id}", TeamA.Contains(id) == round < 13 ? MapSide.T : MapSide.CT, null);

	#endregion
}
