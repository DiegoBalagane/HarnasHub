namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Every tunable number of the best-plays engine. Values marked "estimate" are starting points to calibrate.</summary>
public static class BestPlaysRules
{
	#region Public Fields

	/// <summary>Horizontal distance in world units within which two landings or two throw spots are the same (estimate).</summary>
	public const float SpotRadius = 150f;

	/// <summary>Vertical distance in world units within which two spots are on the same floor (estimate).</summary>
	public const float SpotHeight = 100f;

	/// <summary>Radius in world units of one player position in a tactic (estimate).</summary>
	public const float PositionRadius = 250f;

	/// <summary>Seconds after the detonation at which the change of the win chance is read.</summary>
	public const float AfterDetonationSeconds = 15f;

	/// <summary>Minimum rounds of a grenade group from pro demos (estimate).</summary>
	public const int ProNadeRounds = 10;

	/// <summary>Minimum series of a pro grenade group or tactic (estimate).</summary>
	public const int ProSeries = 3;

	/// <summary>Minimum rounds of a grenade group from our matches (estimate).</summary>
	public const int OwnNadeRounds = 5;

	/// <summary>Minimum matches of our grenade group or tactic (estimate).</summary>
	public const int OwnMatches = 2;

	/// <summary>Minimum rounds of a pro tactic (estimate).</summary>
	public const int ProTacticRounds = 8;

	/// <summary>Minimum rounds of our tactic (estimate).</summary>
	public const int OwnTacticRounds = 4;

	/// <summary>Pull of a grenade result towards zero: n × mean / (n + k) (estimate).</summary>
	public const int NadeShrinkage = 60;

	/// <summary>Pull of a tactic result towards zero (estimate).</summary>
	public const int TacticShrinkage = 40;

	/// <summary>Rounds a result needs to be labelled confirmed.</summary>
	public const int ConfirmedRounds = 30;

	/// <summary>Series a result needs to be labelled confirmed.</summary>
	public const int ConfirmedSeries = 5;

	/// <summary>Series below which no interval is given.</summary>
	public const int IntervalMinSeries = 5;

	/// <summary>Length of the T execute window in seconds.</summary>
	public const float TerroristWindowSeconds = 20f;

	/// <summary>Length of the CT setup window from the round start in seconds.</summary>
	public const float CounterTerroristWindowSeconds = 35f;

	/// <summary>Second at which CT positions are read.</summary>
	public const int CounterTerroristPositionSecond = 15;

	/// <summary>Fewest grenades of a T set.</summary>
	public const int TerroristMinGrenades = 3;

	/// <summary>Fewest grenades of a CT set.</summary>
	public const int CounterTerroristMinGrenades = 2;

	/// <summary>Most grenades of one set.</summary>
	public const int MaxSetGrenades = 8;

	/// <summary>Share of a set's rounds a position must be occupied in.</summary>
	public const double PositionShare = 0.6;

	/// <summary>Most positions of one tactic.</summary>
	public const int MaxPositions = 5;

	/// <summary>Fewest positions a CT tactic needs.</summary>
	public const int CounterTerroristMinPositions = 3;

	/// <summary>Horizontal speed below which a throw counts as standing, in units per second (estimate).</summary>
	public const float StandingSpeed = 15f;

	/// <summary>Horizontal speed up to which a throw counts as walking (estimate).</summary>
	public const float WalkingSpeed = 135f;

	#endregion
}
