#region Usings

using System.Text.Json;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class TacticFinderTests
{
	#region Public Methods

	[Fact]
	public void A_repeated_round_becomes_one_tactic_from_the_setup_to_the_end()
	{
		var tactic = Assert.Single(Find(Rounds(8, 4)));

		Assert.Equal("Wbicie na A", tactic.Name);
		Assert.Equal((8, 8, 4), (tactic.Rounds, tactic.Wins, tactic.Series));
		Assert.Equal(0.5, tactic.WinDifference!.Value, 6);
		Assert.Equal(("A", 1d), (tactic.MainSite, tactic.PlantShare));
		Assert.Equal(EvidenceLevel.Preliminary, tactic.Evidence);
		Assert.Equal(
			[PlayPhase.Setup, PlayPhase.ExecuteA, PlayPhase.Plant, PlayPhase.PostPlant, PlayPhase.Other],
			tactic.Steps.Select(s => s.Phase));
		Assert.Equal([1, 2, 3, 4, 5], tactic.Players.Select(p => p.Slot));
		Assert.All(tactic.Players, p => Assert.False(string.IsNullOrWhiteSpace(p.Task)));
		Assert.All(tactic.Steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Description)));
		Assert.Null(tactic.Steps[1].BombX);
		Assert.NotNull(tactic.Steps[2].BombX);
	}

	[Fact]
	public void Every_grenade_has_a_thrower_a_time_a_purpose_and_a_lineup()
	{
		var thrown = Assert.Single(Assert.Single(Find(Rounds(8, 4))).Steps.SelectMany(s => s.Throws));

		Assert.InRange(thrown.Slot, 1, 5);
		Assert.Equal(38f, thrown.Second);
		Assert.Equal("Zasłania rejon A na czas wejścia na A.", thrown.Purpose);
		Assert.Equal(1d, thrown.Share);
		Assert.NotNull(thrown.Lineup);
	}

	[Theory]
	[InlineData(7, 4)]
	[InlineData(8, 2)]
	public void Too_little_repetition_gives_an_example_without_statistics(int rounds, int series)
	{
		var tactic = Assert.Single(Find(Rounds(rounds, series)));

		Assert.Equal((EvidenceLevel.Example, 1), (tactic.Evidence, tactic.Rounds));
		Assert.Null(tactic.Wins);
		Assert.Null(tactic.Series);
		Assert.Null(tactic.ExpectedWinRate);
		Assert.Null(tactic.WinDifference);
		Assert.Null(tactic.PlantShare);
		Assert.All(tactic.Steps.SelectMany(s => s.Throws), t => Assert.Null(t.Share));
	}

	[Fact]
	public void Two_rounds_or_lost_rounds_show_nothing()
	{
		Assert.Empty(Find(Rounds(2, 2)));
		Assert.Empty(Find(Rounds(8, 4, won: false)));
		Assert.Empty(TacticFinder.Find(Rounds(8, 4), Layout, EvenOdds, MapSide.T, 0));
	}

	[Fact]
	public void The_result_depends_only_on_the_rounds()
	{
		var rounds = Rounds(10, 5);
		var again = rounds.AsEnumerable().Reverse()
			.OrderBy(r => r.MatchKey, StringComparer.Ordinal).ThenBy(r => r.Number).ToList();

		Assert.Equal(JsonSerializer.Serialize(Find(rounds)), JsonSerializer.Serialize(Find(again)));
	}

	[Theory]
	[InlineData(PlayPhase.MidControl, null, 40, "Zajęcie mida → wbicie na A")]
	[InlineData(PlayPhase.MapControl, "Water", 40, "Kontrola: Water → wbicie na A")]
	[InlineData(PlayPhase.Rotation, null, 40, "Zmyłka na B → wbicie na A")]
	[InlineData(PlayPhase.Plant, null, 35, "Szybkie wbicie na A")]
	[InlineData(PlayPhase.Plant, null, 75, "Wbicie na A")]
	[InlineData(PlayPhase.Plant, null, 76, "Późne wbicie na A")]
	public void Attack_names_say_how_the_site_was_reached(PlayPhase phase, string? place, int entry, string expected) =>
		Assert.Equal(expected, Name(MapSide.T, entry, new PhaseStart(phase, 1, place)));

	[Theory]
	[InlineData(PlayPhase.Retake, "Odbicie A")]
	[InlineData(PlayPhase.Rotation, "Obrona A z rotacją")]
	[InlineData(PlayPhase.Hold, "Obrona A")]
	public void Defence_names_say_how_the_site_was_kept(PlayPhase phase, string expected) =>
		Assert.Equal(expected, Name(MapSide.CT, 40, new PhaseStart(phase, 41)));

	[Fact]
	public void Equal_names_are_told_apart_by_the_way_in_and_then_by_a_number() =>
		Assert.Equal(
			["Wbicie na A przez Palace", "Wbicie na A", "Wbicie na A (wersja 2)", "Wbicie na B"],
			PlayTexts.Distinct([("Wbicie na A", "Palace"), ("Wbicie na A", null), ("Wbicie na A", null), ("Wbicie na B", "Apartments")]));

	#endregion

	#region Private Methods

	private static List<SideRound> Rounds(int count, int series, bool won = true) =>
		Enumerable.Range(0, count)
			.Select(i => EntryOnA(i + 2, i % series, won))
			.OrderBy(r => r.MatchKey, StringComparer.Ordinal)
			.ThenBy(r => r.Number)
			.ToList();

	private static List<BestTacticDto> Find(IReadOnlyList<SideRound> rounds) =>
		TacticFinder.Find(rounds, Layout, EvenOdds, MapSide.T, 10);

	private static string Name(MapSide side, int entry, PhaseStart step) =>
		PlayTexts.TacticName(side, new RoundPhases(HarnasHub.Application.Abstractions.DemoBombSite.A, entry, entry, [step]), [step]);

	#endregion
}
