#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Whose demos are read.</summary>
public enum PlaySource
{
	Pro = 0,
	Own = 1
}

/// <summary>How the thrower moved at the throw.</summary>
public enum ThrowMovement
{
	Standing = 0,
	Walking = 1,
	Running = 2,
	Jumping = 3
}

/// <summary>Where to stand and aim: feet position in world units and view angles in degrees.</summary>
public record LineupDto(float X, float Y, float Z, float Pitch, float Yaw, ThrowMovement Movement, bool Crouched);

/// <summary>One recommended grenade. Positions are radar fractions; chances, rates and changes are fractions of one;
/// effect numbers are per throw and null when not collected.</summary>
public record BestNadeDto(
	int Id,
	GrenadeType Type,
	string Title,
	string Description,
	float ThrowX,
	float ThrowY,
	float LandX,
	float LandY,
	string? ThrowZone,
	string? LandZone,
	float MedianSecond,
	int Rounds,
	int Series,
	EstimateDto ChanceChange,
	double WinRate,
	double ExpectedWinRate,
	double? EnemiesBlinded,
	double? TeammatesBlinded,
	double? Damage,
	EvidenceLevel Evidence,
	LineupDto? Lineup,
	Guid? ExistingNadeId);

/// <summary>One grenade of a recommended tactic.</summary>
public record TacticNadeDto(
	GrenadeType Type,
	string Title,
	string Description,
	float ThrowX,
	float ThrowY,
	float LandX,
	float LandY,
	float Second);

/// <summary>A place players stood in, with the share of the tactic's rounds it was occupied in.</summary>
public record TacticPositionDto(float X, float Y, string? Zone, double Share);

/// <summary>One recommended tactic; plant numbers are given for the T side only.</summary>
public record BestTacticDto(
	int Id,
	string Name,
	EconomyType Economy,
	string Note,
	IReadOnlyList<TacticNadeDto> Nades,
	IReadOnlyList<TacticPositionDto> Positions,
	int Rounds,
	int Series,
	double WinRate,
	double ExpectedWinRate,
	EstimateDto WinDifference,
	double? PlantShare,
	string? MainSite,
	EvidenceLevel Evidence);

/// <summary>The result of one generation; a shortage sentence is set when fewer results exist than were asked for.</summary>
public record BestPlaysDto(
	MapName MapName,
	MapSide Side,
	PlaySource Source,
	ChanceSource ChanceSource,
	int? ModelVersion,
	int Matches,
	int SkippedMatches,
	int Series,
	int Rounds,
	IReadOnlyList<BestNadeDto> Nades,
	IReadOnlyList<BestTacticDto> Tactics,
	string? NadesShortage,
	string? TacticsShortage);
