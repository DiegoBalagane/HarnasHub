#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>The anonymous situation of a round at one moment, seen from the T side. It deliberately carries nothing that
/// identifies a player, team, match, date or round number. <paramref name="TBuy"/> and <paramref name="CtBuy"/> are read
/// only by <see cref="FrequencyBaseline"/> for the round-start table, never by <see cref="RoundFeatures"/>.</summary>
public record RoundState(
	MapName? Map,
	int TAlive,
	int CtAlive,
	int TEquipment,
	int CtEquipment,
	int THelmets,
	int CtHelmets,
	int CtDefusers,
	int THealth,
	int CtHealth,
	float SecondsIntoRound,
	float? SecondsSincePlant,
	BuyType TBuy,
	BuyType CtBuy)
{
	/// <summary>Whether the bomb is down.</summary>
	public bool BombPlanted => SecondsSincePlant is not null;

	/// <summary>The T result when the rules already settle it (no CT left, or no T left without a bomb), otherwise null.</summary>
	public bool? DecidedTerroristWin => (TAlive, CtAlive) switch
	{
		(0, _) when !BombPlanted => false,
		(_, 0) => true,
		_ => null
	};
}

/// <summary>What happened at a sampled moment of a round.</summary>
public enum RoundMomentKind
{
	Start = 0,
	Kill = 1,
	BombPlant = 2
}

/// <summary>One sampled moment: the state right after the event. <paramref name="Kill"/> is set for kill moments only, so
/// the key-moments view can say who died; it never reaches the model.</summary>
public record RoundMoment(RoundMomentKind Kind, float Second, RoundState State, DemoKill? Kill);

/// <summary>A usable round: its outcome and its moments in time order, the first one always being the start.</summary>
public record ExtractedRound(int RoundNumber, bool TerroristsWon, IReadOnlyList<RoundMoment> Moments);
