#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>A point on the map in world units together with its radar fractions.</summary>
public record Spot(float X, float Y, float Z, float RadarX, float RadarY);

/// <summary>One thrown grenade of the requested side. <paramref name="After"/> is null when the round ended before the
/// change could be read; the effect numbers are null when the demo did not record what they need.</summary>
public record PlayThrow(
	int Id,
	GrenadeType Type,
	float Second,
	Spot Land,
	Spot From,
	DemoThrowLineup? Lineup,
	RoundState Before,
	RoundState? After,
	int? EnemiesBlinded,
	int? TeammatesBlinded,
	int? Damage);

/// <summary>The part of one round a tactic is built from: the grenades thrown in it and where the side stood.</summary>
public record PlayWindow(
	RoundState Start,
	BuyType Buy,
	BuyType EnemyBuy,
	IReadOnlyList<PlayThrow> Throws,
	IReadOnlyList<Spot> Positions);

/// <summary>One usable round seen from the requested side. <paramref name="Window"/> is null for pistol rounds and rounds
/// without a window.</summary>
public record SideRound(
	string MatchKey,
	string SeriesKey,
	int Number,
	bool Won,
	IReadOnlyList<PlayThrow> Throws,
	PlayWindow? Window,
	bool Planted,
	string? Site);

/// <summary>The states of one round the frequency table learns from.</summary>
public record TableRound(string SeriesKey, bool TerroristsWon, IReadOnlyList<RoundState> States);
