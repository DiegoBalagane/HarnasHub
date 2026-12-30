#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Part of a round. The names are the same as those of the phases of a saved tactic, because the API sends them
/// as text.</summary>
public enum PlayPhase
{
	Setup = 0,
	MidControl = 1,
	MapControl = 2,
	ExecuteA = 3,
	ExecuteB = 4,
	Plant = 5,
	PostPlant = 6,
	Rotation = 7,
	Hold = 8,
	Retake = 9,
	Other = 10
}

/// <summary>When a phase starts. <paramref name="Place"/> is the zone of <see cref="PlayPhase.MapControl"/>.</summary>
public record PhaseStart(PlayPhase Phase, int Second, string? Place = null);

/// <summary>What happened in a round: the attacked site, the second the entry starts with its first grenade, the second
/// the group is on the site, and the phases in time order. The setup is not among them, because it depends on which
/// grenades matter.</summary>
public record RoundPhases(DemoBombSite Site, int EntryStart, int Entry, IReadOnlyList<PhaseStart> Starts)
{
	/// <summary>False when the attack on the site was stopped before anybody stood on it; only cheap rounds keep those.</summary>
	public bool Reached { get; init; } = true;

	/// <summary>Whether the round has a phase.</summary>
	public bool Has(PlayPhase phase) => Starts.Any(s => s.Phase == phase);

	/// <summary>The zone the T side controlled before the entry, when there was one.</summary>
	public string? ControlZone => Starts.FirstOrDefault(s => s.Phase == PlayPhase.MapControl)?.Place;
}

/// <summary>The phases of a round, or why it has none.</summary>
public record PhaseResult(RoundPhases? Phases, string? Reason);
