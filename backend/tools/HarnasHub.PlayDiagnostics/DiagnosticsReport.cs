#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.PlayDiagnostics;

/// <summary>Prints the layout of the map, the phases of the rounds and the finished results.</summary>
internal sealed class DiagnosticsReport(TextWriter output, MapLayout layout, MapSide side, RoundKind kind)
{
	#region Private Fields

	private static readonly IReadOnlyDictionary<int, ThrowRepetition> NoRepetitions = new Dictionary<int, ThrowRepetition>();

	#endregion

	#region Public Methods

	/// <summary>The found centres and how far the real plants were from them.</summary>
	public void Layout(IReadOnlyList<KnownPlant> plants)
	{
		output.WriteLine($"== Mapa {layout.Map}, strona {side}, rodzaj rundy {kind}");
		output.WriteLine($"A {Point(layout.A)}  B {Point(layout.B)}  mid {Point(layout.Mid)}  spawn CT {Point(layout.CtSpawn)}");
		foreach (var site in plants.GroupBy(p => p.Site).OrderBy(g => g.Key))
		{
			if (layout.Site(site.Key) is not { } centre)
			{
				output.WriteLine($"Podłożenia {site.Key}: {site.Count()}, za mało na środek site'u");
				continue;
			}

			output.WriteLine(
				$"Podłożenia {site.Key}: {site.Count()}, najdalej {site.Max(p => centre.DistanceTo(p.At)):0} w poziomie "
				+ $"i {site.Max(p => MathF.Abs(centre.Z - p.At.Z)):0} w pionie; na sicie {site.Count(p => layout.OnSite(p.At, site.Key))}");
		}
	}

	/// <summary>Every round with its phases, players and grenades.</summary>
	public void Rounds(IReadOnlyList<SideRound> rounds)
	{
		foreach (var round in rounds.Where(r => r.Play is not null))
		{
			var (phases, reason) = PhaseDetector.Detect(round, layout);
			output.WriteLine();
			output.Write($"-- {round.MatchKey[..Math.Min(28, round.MatchKey.Length)]} runda {round.Number}, {(round.Won ? "wygrana" : "przegrana")}, {round.Play!.Duration:0} s: ");
			if (phases is null)
			{
				output.WriteLine(reason);
				continue;
			}

			if (StepBuilder.Build(round, phases, layout, NoRepetitions) is not { } built)
			{
				output.WriteLine($"za mało momentów ({string.Join(", ", phases.Starts.Select(s => $"{s.Phase} {s.Second}"))})");
				continue;
			}

			output.WriteLine($"{built.Name}; wejście {phases.EntryStart}–{phases.Entry}");
			Tactic(built.Players, built.Steps);
			foreach (var (thrown, verdict) in built.Verdicts.Where(v => !v.Verdict.Keep))
			{
				output.WriteLine($"     odrzucony {Describe(thrown)}: {verdict.Reason}");
			}
		}
	}

	/// <summary>How often each phase, name and verdict happens.</summary>
	public void Summary(IReadOnlyList<SideRound> rounds)
	{
		var played = rounds.Where(r => r.Play is not null).ToList();
		var detected = played.Select(r => (Round: r, Result: PhaseDetector.Detect(r, layout))).ToList();
		var built = detected
			.Where(x => x.Result.Phases is not null)
			.Select(x => StepBuilder.Build(x.Round, x.Result.Phases!, layout, NoRepetitions))
			.ToList();
		var shown = built.OfType<BuiltRound>().ToList();

		output.WriteLine();
		output.WriteLine($"== Rundy: {rounds.Count}, pasujące {played.Count}, z fazami {built.Count}, do pokazania {shown.Count}");
		Counts("Odrzucone", detected.Where(x => x.Result.Phases is null).Select(x => x.Result.Reason!));
		Counts("Nazwy", shown.Select(b => b.Name));
		Counts("Fazy", shown.SelectMany(b => b.Steps.Select(s => s.Title)));
		Counts("Liczba momentów", shown.Select(b => $"{b.Steps.Count}"));
		Counts("Role", shown.SelectMany(b => b.Players.Select(p => p.Label)));
		Counts("Rotacje w rundzie", shown.Select(b => $"{b.Steps.Sum(s => s.Positions.Count(p => p.IsRotation))}"));
		Counts("Granaty w taktyce", shown.Select(b => $"{b.Steps.Sum(s => s.Throws.Count)}"));
		foreach (var type in shown.SelectMany(b => b.Verdicts).GroupBy(v => v.Throw.Type).OrderBy(g => g.Key))
		{
			Counts($"{type.Key}", type.Select(v => $"{(v.Verdict.Keep ? "+" : "-")} {v.Verdict.Reason}"));
		}
	}

	/// <summary>What the generator would return.</summary>
	public void Results(IReadOnlyList<SideRound> rounds, IRoundChance chance)
	{
		Neighbours(rounds);
		output.WriteLine();
		output.WriteLine("== Granaty: grupy z wymaganą liczbą rund i spotkań, udział tego samego ustawienia, efekt na rzut");
		foreach (var (type, throws) in Groups(rounds))
		{
			var aimed = throws.Count(t => t.Throw.Lineup is not null);
			output.WriteLine(
				$"   {PlayTexts.NadeTitle(type, layout, throws[0].Throw.From, throws[0].Throw.Land)}: rundy {throws.Count}, "
				+ $"ustawienie {(double)ThrowSelection.SameLineup(throws.Select(t => t.Throw).ToList()).Count / Math.Max(1, aimed):P0}, "
				+ $"oślepieni {throws.Average(t => t.Throw.EnemiesBlinded):0.0}, obrażenia {throws.Average(t => t.Throw.Damage):0}, "
				+ $"wygrane {throws.Average(t => t.Round.Won ? 1d : 0d):P0}");
		}

		output.WriteLine();
		output.WriteLine("== Granaty: wynik");
		foreach (var nade in NadeRanker.Rank(rounds, layout, chance, side, 20, kind))
		{
			output.WriteLine(
				$"{nade.Id}. {nade.Title}: {nade.Purpose} typowo {PlayTexts.Time(nade.MedianSecond)}, rundy {nade.Rounds} z {nade.TotalRounds}, wygrane {nade.Wins}, serie {nade.Series}, "
				+ $"zmiana {nade.ChanceChange.Value:0.000}, {nade.Lineup?.Movement}");
		}

		output.WriteLine();
		output.WriteLine("== Taktyki");
		foreach (var tactic in TacticFinder.Find(rounds, layout, chance, side, 10, kind))
		{
			output.WriteLine();
			output.WriteLine(
				$"{tactic.Id}. {tactic.Name} [{tactic.Economy}, {tactic.Evidence}] runda {tactic.RoundNumber}"
				+ $"{(tactic.ModelWon ? string.Empty : " (przegrana)")}, rundy {tactic.Rounds} z {tactic.TotalRounds}, "
				+ $"wygrane {tactic.Wins}, serie {tactic.Series}, oczekiwane {tactic.ExpectedWinRate:0.00}, różnica {tactic.WinDifference?.Value:0.00}");
			Tactic(tactic.Players, tactic.Steps);
		}
	}

	#endregion

	#region Private Methods

	// How close the rounds are to each other, to choose the similarity threshold.
	private void Neighbours(IReadOnlyList<SideRound> rounds)
	{
		var outlines = rounds
			.Select(r => (Round: r, PhaseDetector.Detect(r, layout).Phases))
			.Where(x => x.Phases is not null)
			.Select(x => RoundOutline.Create(x.Round, x.Phases!))
			.ToList();
		output.WriteLine();
		output.WriteLine("== Podobieństwo rund między rundami na ten sam site");
		foreach (var site in outlines.GroupBy(o => o.Phases.Site).OrderBy(g => g.Key))
		{
			var list = site.ToList();
			var (distances, kinds) = PatternFinder.Compare(list, side);
			output.WriteLine($"{site.Key}: rund {list.Count}");
			foreach (var limit in new[] { 0.40, 0.45, 0.50, 0.55, 0.60, 0.65 })
			{
				var pairs = Pairs(list.Count).Where(x => distances[x.I, x.J] <= limit).ToList();
				var densest = Enumerable.Range(0, list.Count)
					.Select(i => Enumerable.Range(0, list.Count).Where(j => distances[i, j] <= limit).ToList())
					.MaxBy(n => n.Count)!;
				output.WriteLine(
					$"   próg {limit:0.00}: pary {pairs.Count}, ten sam rodzaj {pairs.Count(x => kinds[x.I] == kinds[x.J]) / Math.Max(1d, pairs.Count):P0}, "
					+ $"ten sam mecz {pairs.Count(x => list[x.I].Round.MatchKey == list[x.J].Round.MatchKey) / Math.Max(1d, pairs.Count):P0}, "
					+ $"największe skupienie {densest.Count} rund z {densest.Select(j => list[j].Round.SeriesKey).Distinct().Count()} meczów");
			}

			var all = Pairs(list.Count).ToList();
			output.WriteLine(
				$"   wszystkie pary {all.Count}: ten sam rodzaj {all.Count(x => kinds[x.I] == kinds[x.J]) / Math.Max(1d, all.Count):P0}, "
				+ $"ten sam mecz {all.Count(x => list[x.I].Round.MatchKey == list[x.J].Round.MatchKey) / Math.Max(1d, all.Count):P0}");
		}
	}

	private static IEnumerable<(int I, int J)> Pairs(int count) =>
		from i in Enumerable.Range(0, count) from j in Enumerable.Range(i + 1, count - i - 1) select (i, j);

	private static IEnumerable<(GrenadeType Type, List<(SideRound Round, PlayThrow Throw)> Throws)> Groups(IReadOnlyList<SideRound> rounds) =>
		rounds
			.SelectMany(r => r.Throws.Select(t => (Round: r, Throw: t)))
			.GroupBy(x => x.Throw.Type)
			.OrderBy(g => g.Key)
			.SelectMany(type => SpotClusterer
				.Cluster(type.ToList(), x => x.Throw.Land, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight)
				.SelectMany(l => SpotClusterer.Cluster(l, x => x.Throw.From, BestPlaysRules.SpotRadius, BestPlaysRules.SpotHeight))
				.Select(g => g.GroupBy(x => (x.Round.MatchKey, x.Round.Number)).Select(r => r.First()).ToList())
				.Where(g => g.Count >= BestPlaysRules.ProNadeRounds
					&& g.Select(x => x.Round.SeriesKey).Distinct().Count() >= BestPlaysRules.ProSeries)
				.OrderByDescending(g => g.Count)
				.Select(g => (type.Key, g)));

	private void Tactic(IReadOnlyList<PlayPlayerDto> players, IReadOnlyList<PlayStepDto> steps)
	{
		foreach (var player in players)
		{
			output.WriteLine($"   ({player.Slot}) {player.Label}: {player.Task}");
		}

		foreach (var step in steps)
		{
			output.WriteLine($"   {PlayTexts.Time(step.Second)} {step.Title.ToUpperInvariant()} — {step.Description}");
			var rotations = step.Positions.Where(p => p.IsRotation).Select(p => $"({p.Slot}) {p.Note}").ToList();
			output.WriteLine($"        żywi {string.Join(",", step.Positions.Select(p => p.Slot))}{(rotations.Count > 0 ? $"; {string.Join(" ", rotations)}" : string.Empty)}");
			foreach (var t in step.Throws)
			{
				output.WriteLine($"        {PlayTexts.Time(t.Second)} ({t.Slot}) {PlayTexts.Label(t.Type)}: {t.Purpose} {t.Effect} {(t.Share is { } share ? $"{share:P0} rund" : string.Empty)}");
			}
		}
	}

	private void Counts(string title, IEnumerable<string> values) =>
		output.WriteLine($"{title}: " + string.Join(", ", values
			.GroupBy(v => v)
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key, StringComparer.Ordinal)
			.Select(g => $"{g.Key} {g.Count()}")));

	private string Describe(PlayThrow thrown) =>
		$"{PlayTexts.NadeTitle(thrown.Type, layout, thrown.From, thrown.Land)} {PlayTexts.Time(thrown.Second)}";

	private static string Point(Spot? spot) => spot is null ? "nieznany" : $"({spot.X:0}, {spot.Y:0}, {spot.Z:0})";

	#endregion
}
