#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>How the thrower moved at the throw.</summary>
public enum ThrowMovement
{
	Standing = 0,
	Walking = 1,
	Running = 2,
	Jumping = 3
}

/// <summary>Where to stand and aim: feet position in world units and view angles in degrees at the moment the grenade
/// left the hand. The approach is the radar point the thrower ran from, null when they stood still.</summary>
public record LineupDto(
	float X, float Y, float Z, float Pitch, float Yaw, ThrowMovement Movement, bool Crouched, float? ApproachX, float? ApproachY);

/// <summary>One recommended grenade. Positions are radar fractions; chances, rates and changes are fractions of one;
/// effect numbers are per throw and null when not collected.</summary>
public record BestNadeDto(
	int Id,
	GrenadeType Type,
	string Title,
	string Purpose,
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
	Guid? ExistingNadeId)
{
	/// <summary>Of <see cref="Rounds"/>, how many the side won.</summary>
	public int Wins { get; init; }

	/// <summary>All rounds of the asked kind that were searched.</summary>
	public int TotalRounds { get; init; }
}

/// <summary>One of the five places in a tactic. The assignment is always empty here; it is part of the shape a saved
/// tactic has.</summary>
public record PlayPlayerDto(int Slot, string Label, string? Task, TeamRole SuggestedRole)
{
	/// <summary>Always null: a generated tactic belongs to nobody yet.</summary>
	public Guid? AssignedUserId => null;

	/// <summary>Always null: see <see cref="SuggestedRole"/>.</summary>
	public TeamRole? AssignedRole => null;
}

/// <summary>Where a player is when a step starts; the path leads to their place in the next one, as x, y pairs.</summary>
public record PlayPositionDto(int Slot, float X, float Y, IReadOnlyList<float> Path, bool IsRotation, string? Note);

/// <summary>A grenade thrown during a step. <paramref name="Share"/> is the part of the pattern's rounds it was thrown in,
/// null for an example; <paramref name="Effect"/> is what it did in the shown round, null when nothing was measured.</summary>
public record PlayThrowDto(
	int Slot,
	GrenadeType Type,
	float ThrowX,
	float ThrowY,
	float LandX,
	float LandY,
	float Second,
	string Purpose,
	LineupDto? Lineup,
	double? Share,
	string? Effect)
{
	/// <summary>Always null: a generated throw is not in the library.</summary>
	public Guid? NadeEntryId => null;
}

/// <summary>One moment of the round, from its second to the start of the next one; the bomb is given once it is down.</summary>
public record PlayStepDto(
	PlayPhase Phase,
	int Second,
	string Title,
	string Description,
	float? BombX,
	float? BombY,
	IReadOnlyList<PlayPositionDto> Positions,
	IReadOnlyList<PlayThrowDto> Throws)
{
	/// <summary>Always empty: notes on the radar exist in saved tactics only.</summary>
	public IReadOnlyList<string> Points => [];
}

/// <summary>One recommended tactic: a real round (<paramref name="DemoId"/>, <paramref name="RoundNumber"/>) standing for a
/// pattern of <paramref name="Rounds"/> rounds. For <see cref="EvidenceLevel.Example"/> the round stands for itself only and
/// every number but <paramref name="Rounds"/> is null. Plant numbers are given for the T side only. A play chosen by how
/// often it happens has no expected win rate and no difference.</summary>
public record BestTacticDto(
	int Id,
	string Name,
	EconomyType Economy,
	EvidenceLevel Evidence,
	IReadOnlyList<PlayPlayerDto> Players,
	IReadOnlyList<PlayStepDto> Steps,
	Guid DemoId,
	int RoundNumber,
	int Rounds,
	int? Wins,
	int? Series,
	double? ExpectedWinRate,
	EstimateDto? WinDifference,
	string? MainSite,
	double? PlantShare)
{
	/// <summary>All rounds of the asked kind that were searched.</summary>
	public int TotalRounds { get; init; }

	/// <summary>Whether the shown round was won; a cheap play that never won is shown with a lost one.</summary>
	public bool ModelWon { get; init; } = true;
}

/// <summary>The result of one generation; a shortage sentence is set when fewer results exist than were asked for.</summary>
public record BestPlaysDto(
	MapName MapName,
	MapSide Side,
	ChanceSource ChanceSource,
	int? ModelVersion,
	int Matches,
	int SkippedMatches,
	int Series,
	int Rounds,
	IReadOnlyList<BestNadeDto> Nades,
	IReadOnlyList<BestTacticDto> Tactics,
	string? NadesShortage,
	string? TacticsShortage)
{
	/// <summary>Results are kept in the database as they were, so a reader can tell the current shape from an older one.</summary>
	public const int CurrentVersion = 3;

	/// <summary>Version of this shape.</summary>
	public int Version { get; init; } = CurrentVersion;

	/// <summary>The kind of round that was asked for.</summary>
	public RoundKind RoundKind { get; init; }
}
