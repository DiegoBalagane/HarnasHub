#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.GenerateBestPlays;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

/// <summary>Pistol, eco and force rounds: chosen by how often they are played, with their own thresholds.</summary>
public class RoundKindTests
{
	#region Public Methods

	[Theory]
	[InlineData(RoundKind.Any, "Force,Full")]
	[InlineData(RoundKind.Pistol, "Pistol")]
	[InlineData(RoundKind.Eco, "Eco,SemiEco")]
	[InlineData(RoundKind.Force, "Force")]
	[InlineData(RoundKind.Full, "Full")]
	public void A_kind_takes_the_buys_it_names(RoundKind kind, string buys) =>
		Assert.Equal(buys, string.Join(",", Enum.GetValues<BuyType>().Where(buy => kind.Matches(buy))));

	[Fact]
	public void A_cheap_play_needs_no_win_and_no_grenade()
	{
		var rounds = Enumerable.Range(2, 3).Select(n => Rush(n, RoundKind.Eco, won: false)).ToList();

		var tactic = Assert.Single(Find(rounds, RoundKind.Eco));

		Assert.Equal((3, 0, 3), (tactic.Rounds, tactic.Wins, tactic.TotalRounds));
		Assert.False(tactic.ModelWon);
		Assert.Equal((EconomyType.Eco, EvidenceLevel.Preliminary), (tactic.Economy, tactic.Evidence));
		Assert.Null(tactic.ExpectedWinRate);
		Assert.Null(tactic.WinDifference);
		Assert.Empty(tactic.Steps.SelectMany(s => s.Throws));
		Assert.EndsWith("runda przegrana.", tactic.Steps[^1].Description);
		Assert.All(tactic.Steps[0].Positions, p => Assert.InRange(p.Slot, 1, 5));
	}

	[Fact]
	public void The_shown_round_is_a_won_one_when_there_is_one()
	{
		var rounds = new[] { Rush(2, RoundKind.Force, won: false), Rush(3, RoundKind.Force, won: true) };

		var tactic = Assert.Single(Find(rounds, RoundKind.Force));

		Assert.Equal((3, true, 1), (tactic.RoundNumber, tactic.ModelWon, tactic.Wins));
	}

	[Fact]
	public void The_most_played_comes_first_and_a_play_seen_once_is_left_out()
	{
		var rounds = new[]
		{
			Rush(2, RoundKind.Eco, won: true, site: SiteB),
			Rush(3, RoundKind.Eco, won: false),
			Rush(4, RoundKind.Eco, won: false),
			Rush(5, RoundKind.Eco, won: false),
			Rush(6, RoundKind.Eco, won: true, site: SiteB)
		};

		var tactics = Find(rounds.Take(4).ToList(), RoundKind.Eco);
		var both = Find(rounds, RoundKind.Eco);

		Assert.Equal(("A", 3), (Assert.Single(tactics).MainSite, tactics[0].Rounds));
		Assert.Equal(["A", "B"], both.Select(t => t.MainSite));
	}

	[Fact]
	public void An_attack_stopped_outside_the_site_still_counts_in_a_cheap_round()
	{
		var outside = At(900f);
		var round = Round(2, false, 0, [], Play(
			MapSide.T, Five(1, 30, (0, TSpawn), (15, outside)), Five(6, 90, (0, SiteA)), duration: 30f) with
		{
			Kind = RoundKind.Pistol
		});

		var phases = PhaseDetector.Detect(round, Layout).Phases;
		var full = PhaseDetector.Detect(round with { Play = round.Play! with { Kind = RoundKind.Any } }, Layout);

		Assert.NotNull(phases);
		Assert.Equal((DemoBombSite.A, 15, false), (phases.Site, phases.Entry, phases.Reached));
		Assert.Null(full.Phases);
		var tactic = Assert.Single(Find([round, round with { Number = 3 }], RoundKind.Pistol));
		Assert.Equal("Szybki atak na A", tactic.Name);
		Assert.Contains(tactic.Steps, s => s.Title == "Atak na A");
	}

	[Fact]
	public void A_cheap_grenade_is_ranked_by_how_often_it_is_thrown_even_when_the_rounds_are_lost()
	{
		var rounds = Enumerable.Range(2, 3)
			.Select(n => Round(n, false, 0, [Throw(0f, lineup: PlayFactory.Lineup, id: n)]))
			.ToList();

		var nade = Assert.Single(NadeRanker.Rank(rounds, Layout, EvenOdds, MapSide.T, 5, RoundKind.Eco));

		Assert.Equal((3, 0, 3), (nade.Rounds, nade.Wins, nade.TotalRounds));
		Assert.Empty(NadeRanker.Rank(rounds, Layout, EvenOdds, MapSide.T, 5));
	}

	[Theory]
	[InlineData(false, false)]
	[InlineData(true, true)]
	public void Little_damage_counts_in_a_cheap_round_only(bool cheap, bool kept)
	{
		var context = new ThrowContext(90f, [SiteA], null, null) { Cheap = cheap };

		Assert.Equal(kept, ThrowRelevance.Judge(Throw(0f, type: GrenadeType.Frag, damage: 12), context).Keep);
	}

	[Fact]
	public void An_unknown_kind_is_rejected() =>
		Assert.False(new GenerateBestPlaysCommandValidator()
			.Validate(new GenerateBestPlaysCommand(MapName.Mirage, MapSide.T, 1, 1, (RoundKind)99))
			.IsValid);

	#endregion

	#region Private Methods

	// Five players run from their spawn onto a site; nobody throws anything.
	private static SideRound Rush(int number, RoundKind kind, bool won, Spot? site = null) =>
		Round(number, won, number % 2, [], Play(
			MapSide.T, Five(1, 60, (0, TSpawn), (20, site ?? SiteA)), Five(6, 90, (0, At(0f, 3000f))), duration: 60f) with
		{
			Kind = kind
		});

	private static List<BestTacticDto> Find(IReadOnlyList<SideRound> rounds, RoundKind kind) =>
		TacticFinder.Find(rounds, Layout, EvenOdds, MapSide.T, 5, kind);

	#endregion
}
