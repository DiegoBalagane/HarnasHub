#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>A point on the map in world units together with its radar fractions.</summary>
public record Spot(float X, float Y, float Z, float RadarX, float RadarY)
{
	/// <summary>Horizontal distance in world units.</summary>
	public float DistanceTo(Spot other) => MathF.Sqrt(MathF.Pow(X - other.X, 2) + MathF.Pow(Y - other.Y, 2));
}

/// <summary>One thrown grenade of the requested side; decoys and throws without a thrower or a landing never get here.
/// <paramref name="Detonation"/> is the typical fuse time when it was not recorded. <paramref name="Approach"/> is where a
/// moving thrower was a second earlier. <paramref name="After"/> is null when the round ended before the change could be
/// read; the effect numbers are null when the demo did not record what they need. <paramref name="FlashKillerId"/> is the
/// teammate who killed a rival this flash had blinded.</summary>
public record PlayThrow(
	int Id,
	GrenadeType Type,
	long ThrowerId,
	float Second,
	float Detonation,
	Spot Land,
	Spot From,
	DemoThrowLineup? Lineup,
	Spot? Approach,
	RoundState Before,
	RoundState? After,
	int? EnemiesBlinded,
	int? TeammatesBlinded,
	int? Damage,
	long? FlashKillerId);

/// <summary>When and where a grenade of the T side landed.</summary>
public record LandedThrow(float Second, Spot Land);

/// <summary>One death that was not a team kill.</summary>
public record PlayKill(float Second, long? KillerId, long VictimId);

/// <summary>The bomb plant. <paramref name="Site"/> is null when neither the demo nor the map zones tell it.</summary>
public record PlayPlant(float Second, long? PlayerId, DemoBombSite? Site, Spot? At);

/// <summary>Everything a tactic can be built from: one round of the asked <see cref="RoundKind"/>.</summary>
public record RoundPlay(
	Guid DemoId,
	DateTime PlayedAtUtc,
	MapSide Side,
	RoundState Start,
	BuyType Buy,
	BuyType EnemyBuy,
	float Duration,
	DemoRoundEndReason EndReason,
	IReadOnlyList<PlayerLine> Team,
	IReadOnlyList<PlayerLine> Enemies,
	IReadOnlyList<LandedThrow> TerroristThrows,
	IReadOnlyList<PlayKill> Kills,
	PlayPlant? Plant)
{
	/// <summary>The kind of round that was asked for; it sets the thresholds of phases and grenades.</summary>
	public RoundKind Kind { get; init; }

	/// <summary>The T side, whichever side was asked for.</summary>
	public IReadOnlyList<PlayerLine> Terrorists => Side == MapSide.T ? Team : Enemies;
}

/// <summary>One usable round seen from the requested side. <paramref name="Play"/> is null for rounds that only feed the
/// grenade ranking.</summary>
public record SideRound(
	string MatchKey,
	string SeriesKey,
	int Number,
	bool Won,
	IReadOnlyList<PlayThrow> Throws,
	RoundPlay? Play);

/// <summary>A plant whose site letter the demo recorded; it teaches where the sites are.</summary>
public record KnownPlant(DemoBombSite Site, Spot At);

/// <summary>The states of one round the frequency table learns from.</summary>
public record TableRound(string SeriesKey, bool TerroristsWon, IReadOnlyList<RoundState> States);
