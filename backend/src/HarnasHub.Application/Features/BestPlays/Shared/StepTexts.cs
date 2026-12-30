#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Describes the moments of one round and the job of each player, in one or two sentences made of facts.</summary>
public sealed class StepTexts(
	SideRound round, RoundPhases phases, MapLayout layout, IReadOnlyList<PlayerRole> roles, IReadOnlyList<PlayThrow> throws)
{
	#region Private Fields

	private readonly RoundPlay _play = round.Play!;
	private readonly Spot _target = layout.Site(phases.Site)!;

	#endregion

	#region Public Properties

	/// <summary>The zone the first player on the site came from; null when it has no name or is the site.</summary>
	public string? EntryZone => roles.FirstOrDefault(r => r.Role == PlayRole.Entry) is { } entry
		&& At(entry.PlayerId, phases.EntryStart) is { } from
		&& !layout.OnSite(from, phases.Site)
			? layout.Zone(from)?.Name
			: null;

	#endregion

	#region Public Methods

	/// <summary>Description of a moment with the grenades thrown in it.</summary>
	public string Step(PhaseStart step, int? nextSecond, IReadOnlyList<PlayThrow> stepThrows) => step.Phase switch
	{
		PlayPhase.Setup => Setup(step.Second),
		PlayPhase.MidControl => Join(Names("Na mid idą", step.Second, nextSecond, layout.OnMid), Lead(step, stepThrows)),
		PlayPhase.MapControl when step.Place is { } zone =>
			Join(Names($"{zone} zajmują", step.Second, nextSecond, s => layout.Zone(s)?.Name == zone), Lead(step, stepThrows)),
		PlayPhase.MapControl => Join(
			_play.Side == MapSide.T ? "Drużyna trzyma zajęte miejsca i czeka z wejściem." : "Drużyna trzyma pozycje, rywale jeszcze nie wchodzą.",
			Lead(step, stepThrows)),
		PlayPhase.ExecuteA or PlayPhase.ExecuteB => Join(Lead(step, stepThrows), Entry()),
		PlayPhase.Hold => Join(
			phases.Reached ? $"Rywale wchodzą na {phases.Site}." : $"Rywale idą na {phases.Site}, ale nie dochodzą na site.",
			Names("Bronią", step.Second, step.Second, s => layout.NearSite(s, phases.Site))),
		PlayPhase.Rotation => _play.Side == MapSide.T
			? $"Drużyna zostawia {(phases.Site == DemoBombSite.A ? DemoBombSite.B : DemoBombSite.A)} i przechodzi pod {phases.Site}."
			: Rotating(step.Second, nextSecond),
		PlayPhase.Plant => Join(Plant(), Alive(step.Second)),
		PlayPhase.PostPlant => Join("Drużyna pilnuje bomby.", Alive(step.Second)),
		PlayPhase.Retake => Join(
			Names("Bombę odbijają", step.Second, step.Second, s => s.DistanceTo(Bomb) <= BestPlaysRules.RetakeRadius), Alive(step.Second)),
		_ => PlayTexts.Ending(_play.EndReason, round.Won)
	};

	/// <summary>What the player does in the whole round.</summary>
	public string Task(PlayerRole role, int setupSecond)
	{
		var thrown = throws
			.Where(t => t.ThrowerId == role.PlayerId)
			.Select(t => $"{PlayTexts.LabelInText(t.Type)} {PlayTexts.Time(t.Second)}")
			.ToList();
		return Join(
			Job(role, setupSecond),
			_play.Side == MapSide.T && _play.Plant?.PlayerId == role.PlayerId ? "Podkłada bombę." : null,
			thrown.Count > 0 ? $"Rzuca: {string.Join(", ", thrown)}." : null);
	}

	#endregion

	#region Private Methods

	private Spot Bomb => _play.Plant?.At ?? _target;

	private string Job(PlayerRole role, int setupSecond)
	{
		var site = phases.Site;
		var goes = phases.Reached ? "Wchodzi" : "Idzie";
		return role.Role switch
		{
			PlayRole.Entry => EntryZone is { } zone ? $"{goes} pierwszy na {site} przez {zone}." : $"{goes} pierwszy na {site}.",
			PlayRole.SecondEntry => $"{goes} na {site} zaraz za pierwszym.",
			PlayRole.Support => phases.Reached ? $"Wspiera wejście na {site}." : $"Wspiera atak na {site}.",
			PlayRole.Awp => $"Gra z AWP{Where(role, phases.EntryStart)}.",
			PlayRole.Lurk => $"Gra daleko od {site}, gdy reszta wchodzi{Where(role, phases.Entry)}.",
			PlayRole.HoldA => "Broni A.",
			PlayRole.HoldB => "Broni B.",
			PlayRole.HoldMid => "Pilnuje mida.",
			PlayRole.Rotation => $"Przechodzi na {site}, gdy rywale wchodzą.",
			PlayRole.HoldAwp => $"Gra z AWP{Where(role, setupSecond)}.",
			PlayRole.Hold => $"Pomaga w obronie {site}.",
			_ => Rifler(role, setupSecond)
		};
	}

	private string Rifler(PlayerRole role, int setupSecond)
	{
		var player = _play.Team.First(p => p.Id == role.PlayerId);
		if (player.At(phases.EntryStart) is not { } from)
		{
			return $"Zaczyna rundę{Where(role, setupSecond)}.";
		}

		if (Seconds(phases.EntryStart, player.LastSecond + 1).Any(s => player.At(s) is { } spot && layout.OnSite(spot, phases.Site)))
		{
			return $"Wchodzi z resztą na {phases.Site}.";
		}

		return phases.Reached
			? $"Ubezpiecza wejście na {phases.Site} ({PlayTexts.Place(layout, from)})."
			: $"Idzie z resztą na {phases.Site} ({PlayTexts.Place(layout, from)}).";
	}

	private string Where(PlayerRole role, int second) =>
		At(role.PlayerId, second) is { } spot ? $" ({PlayTexts.Place(layout, spot)})" : string.Empty;

	private string Setup(int second)
	{
		var spots = _play.Team.Select(p => p.At(second)).OfType<Spot>().ToList();
		if (_play.Side == MapSide.CT)
		{
			int In(MapArea area) => spots.Count(s => layout.Area(s) == area);
			return layout.Mid is null
				? $"Przy A: {In(MapArea.A)}, przy B: {In(MapArea.B)}."
				: $"Przy A: {In(MapArea.A)}, na midzie: {In(MapArea.Mid)}, przy B: {In(MapArea.B)}.";
		}

		var places = spots
			.GroupBy(s => PlayTexts.Place(layout, s))
			.OrderByDescending(g => g.Count())
			.ThenBy(g => g.Key, StringComparer.Ordinal)
			.Select(g => $"{g.Key} ({g.Count()})");
		return $"Gracze na starcie: {string.Join(", ", places)}.";
	}

	private string Entry()
	{
		var first = roles.FirstOrDefault(r => r.Role == PlayRole.Entry);
		var second = roles.FirstOrDefault(r => r.Role == PlayRole.SecondEntry);
		if (first is null)
		{
			return $"Drużyna wchodzi na {phases.Site}.";
		}

		var from = EntryZone is { } zone ? $" przez {zone}" : string.Empty;
		var order = $"{first.Label}{from}{(second is null ? string.Empty : $", a za nim {second.Label}")}";
		return phases.Reached
			? $"Na {phases.Site} wchodzi {order}."
			: $"Na {phases.Site} idzie {order}. Drużyna nie dochodzi na site.";
	}

	private string Plant()
	{
		if (_play.Side == MapSide.CT)
		{
			return $"Rywale podłożyli bombę na {phases.Site}.";
		}

		var planter = roles.FirstOrDefault(r => r.PlayerId == _play.Plant!.PlayerId);
		return planter is null ? $"Bomba podłożona na {phases.Site}." : $"Bombę podkłada {planter.Label}.";
	}

	private string Rotating(int second, int? nextSecond)
	{
		var target = layout.Area(_target);
		var labels = roles
			.Where(r => At(r.PlayerId, phases.EntryStart) is { } from
				&& layout.Area(from) != target
				&& Seconds(second, nextSecond).Any(s => At(r.PlayerId, s) is { } now
					&& _target.DistanceTo(from) - _target.DistanceTo(now) >= BestPlaysRules.RotationApproach))
			.Select(r => r.Label)
			.ToList();
		return labels.Count == 0 ? $"Pomoc przechodzi na {phases.Site}." : $"Na {phases.Site} przechodzą: {string.Join(", ", labels)}.";
	}

	private string? Names(string intro, int from, int? until, Func<Spot, bool> where)
	{
		var labels = roles
			.Where(r => Seconds(from, until).Any(s => At(r.PlayerId, s) is { } spot && where(spot)))
			.Select(r => r.Label)
			.ToList();
		return labels.Count == 0 ? null : $"{intro}: {string.Join(", ", labels)}.";
	}

	private string? Lead(PhaseStart step, IReadOnlyList<PlayThrow> stepThrows) =>
		stepThrows.Count == 0
		|| (step.Phase is not (PlayPhase.ExecuteA or PlayPhase.ExecuteB) && stepThrows[0].Second > step.Second + BestPlaysRules.LeadThrowSeconds)
			? null
			: $"{(stepThrows.Count > 1 ? "Najpierw leci" : "Leci")} {PlayTexts.LabelInText(stepThrows[0].Type)} w: {PlayTexts.Place(layout, stepThrows[0].Land)} ({PlayTexts.Time(stepThrows[0].Second)}).";

	private string Alive(int second) =>
		$"Zostało {_play.Team.Count(p => p.At(second) is not null)} na {_play.Enemies.Count(p => p.At(second) is not null)}.";

	private Spot? At(long playerId, int second) => _play.Team.First(p => p.Id == playerId).At(second);

	private static IEnumerable<int> Seconds(int from, int? until) => Enumerable.Range(from, Math.Max(1, (until ?? from) - from));

	private static string Join(params string?[] sentences) => string.Join(' ', sentences.Where(s => s is not null));

	#endregion
}
