namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Every tunable number of the best-plays engine. Distances are world units, times are seconds. Values marked
/// "estimate" are starting points to calibrate; "checked" ones were compared with real rounds in
/// <c>HarnasHub.PlayDiagnostics</c>.</summary>
public static class BestPlaysRules
{
	#region Spots and samples

	/// <summary>Horizontal distance within which two landings or two throw spots are the same (estimate).</summary>
	public const float SpotRadius = 150f;

	/// <summary>Vertical distance within which two spots are on the same floor (estimate).</summary>
	public const float SpotHeight = 100f;

	/// <summary>Seconds after the detonation at which the change of the win chance is read.</summary>
	public const float AfterDetonationSeconds = 15f;

	/// <summary>Minimum rounds of a grenade group (estimate).</summary>
	public const int ProNadeRounds = 10;

	/// <summary>Minimum series of a grenade group or tactic (estimate).</summary>
	public const int ProSeries = 3;

	/// <summary>Minimum rounds of a repeated tactic (estimate).</summary>
	public const int ProTacticRounds = 8;

	/// <summary>Rounds of one kind from which one may be shown as an example when nothing repeats.</summary>
	public const int ExampleRounds = 3;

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

	#endregion

	#region Pistol, eco and force rounds

	// Chosen by how often they are played, so a much smaller sample is enough and nothing has to win.

	/// <summary>Rounds in which something has to be played to be shown as a repeated play.</summary>
	public const int FrequentTacticRounds = 2;

	/// <summary>Rounds in which a grenade has to be thrown the same way.</summary>
	public const int FrequentNadeRounds = 2;

	/// <summary>Rounds of one result below which it says there are few of them.</summary>
	public const int FrequentResultRounds = 5;

	/// <summary>Rounds of the kind below which every result says so.</summary>
	public const int FrequentSampleRounds = 20;

	/// <summary>Living T players that make a site the target; cheap rounds rarely bring three.</summary>
	public const int FrequentTargetPlayers = 2;

	/// <summary>Fewest steps of a shown round: a short rush is a setup and an entry.</summary>
	public const int FrequentMinSteps = 2;

	/// <summary>Share of rounds from which a smoke or a fire is a repeated one (estimate).</summary>
	public const double FrequentRepeatedShare = 0.25;

	/// <summary>The same for a flash or an HE, which also have to work (estimate).</summary>
	public const double FrequentRepeatedEffectShare = 0.3;

	/// <summary>Damage from which a fire or an HE of a cheap round matters: any at all, against players without a full
	/// buy it decides duels (estimate).</summary>
	public const int FrequentDamage = 1;

	/// <summary>Average blinded rivals of a flash worth learning (estimate).</summary>
	public const double FrequentNadeBlinded = 0.2;

	/// <summary>Average damage of an HE worth learning (estimate).</summary>
	public const double FrequentNadeFragDamage = 5;

	/// <summary>Average damage of a fire worth learning wherever it lands (estimate).</summary>
	public const double FrequentNadeFireDamage = 1;

	#endregion

	#region Map

	/// <summary>Plants of one site from which its centre is their median (checked: a plant is at most 365 away from it).</summary>
	public const int SitePlants = 3;

	/// <summary>Distance from the centre of a site that still is the site (checked: every plant on Mirage and Nuke fits).</summary>
	public const float OnSiteRadius = 650f;

	/// <summary>Distance from the centre of a site that is right outside it (estimate).</summary>
	public const float NearSiteRadius = 1200f;

	/// <summary>Height difference that keeps Nuke's sites, one above the other, apart (checked: they are 370 apart and
	/// plants of one site differ by up to 16).</summary>
	public const float SiteHeight = 170f;

	/// <summary>Distance from every centre beyond which a point belongs to no part of the map (estimate).</summary>
	public const float AreaRadius = 2000f;

	#endregion

	#region Phases

	/// <summary>Players of the T side that make an entry, a presence on mid or in another zone.</summary>
	public const int GroupPlayers = 2;

	/// <summary>Living T players on a site in one second that make it the target of a round without a plant.</summary>
	public const int TargetPlayers = 3;

	/// <summary>Seconds a stay may be interrupted for and still be one stay; samples flicker at the edge of an area.</summary>
	public const int StayGapSeconds = 3;

	/// <summary>How long before the entry the first grenade of the execute may fly.</summary>
	public const float ExecuteLeadSeconds = 20f;

	/// <summary>How long after the entry it still may.</summary>
	public const float ExecuteTailSeconds = 5f;

	/// <summary>Seconds in a row a group has to be on mid or in a zone to control it; walking through takes less
	/// (checked).</summary>
	public const int ControlSeconds = 8;

	/// <summary>How long before the group arrives a grenade on mid opens the phase.</summary>
	public const float MidLeadSeconds = 15f;

	/// <summary>How long before the entry control of a zone has to start.</summary>
	public const int MapControlLeadSeconds = 15;

	/// <summary>Living T players near the other site that make a fake or a turned round.</summary>
	public const int FakePlayers = 3;

	/// <summary>Seconds in a row they have to stay there.</summary>
	public const int FakeSeconds = 5;

	/// <summary>Grenades that have to land there.</summary>
	public const int FakeThrows = 2;

	/// <summary>When the setup of the T side is read at the latest.</summary>
	public const int TerroristSetupSecond = 10;

	/// <summary>When the setup of the CT side is read at the latest.</summary>
	public const int CounterTerroristSetupSecond = 15;

	/// <summary>Until when CT players on mid are taking it rather than rotating through it.</summary>
	public const int CounterTerroristMidBefore = 40;

	/// <summary>How much closer to the attacked site a CT player has to be to count as rotating (estimate).</summary>
	public const float RotationApproach = 500f;

	/// <summary>How far from the bomb a retake starts.</summary>
	public const float RetakeRadius = 1200f;

	/// <summary>Within how many seconds of gathering a retake has to bring a kill or a grenade.</summary>
	public const float RetakeActionSeconds = 10f;

	/// <summary>How far from the bomb that grenade may land.</summary>
	public const float RetakeThrowRadius = 1000f;

	/// <summary>Seconds after the plant at which the positions around the bomb are read.</summary>
	public const int PostPlantDelay = 10;

	/// <summary>How much longer the round has to last for that.</summary>
	public const float PostPlantMinLeft = 3f;

	#endregion

	#region Steps

	/// <summary>Seconds within which only the more important of two steps is kept.</summary>
	public const int StepGapSeconds = 4;

	/// <summary>Seconds without a step before the entry that need one in between.</summary>
	public const int LongGapSeconds = 35;

	/// <summary>Seconds after the last step from which the end of the round gets its own.</summary>
	public const float EndGapSeconds = 10f;

	/// <summary>Most steps of a tactic.</summary>
	public const int MaxSteps = 10;

	/// <summary>Fewest steps of a round that can stand for a tactic.</summary>
	public const int MinSteps = 3;

	/// <summary>How far a simplified path may be from the real one, in radar fractions.</summary>
	public const float PathTolerance = 0.01f;

	/// <summary>Most points of one path.</summary>
	public const int MaxPathPoints = 12;

	/// <summary>Walked distance from which changing the part of the map is a rotation.</summary>
	public const float RotationDistance = 1000f;

	/// <summary>Seconds after the start of a step within which its description mentions the first grenade.</summary>
	public const float LeadThrowSeconds = 8f;

	/// <summary>Distance from the target at which a T player on another part of the map, once the others are on the site, is
	/// the lurker (estimate).</summary>
	public const float LurkDistance = 1800f;

	/// <summary>An entry up to this second is a fast one.</summary>
	public const int FastBefore = 35;

	/// <summary>An entry after this second is a late one.</summary>
	public const int LateAfter = 75;

	#endregion

	#region Similar rounds

	/// <summary>Weight of the positions in the distance of two rounds.</summary>
	public const double PositionWeight = 0.4;

	/// <summary>Weight of the grenades.</summary>
	public const double ThrowWeight = 0.4;

	/// <summary>Weight of the time of the entry.</summary>
	public const double TimeWeight = 0.2;

	/// <summary>Average distance between players from which positions have nothing in common.</summary>
	public const float FullPositionDistance = 1000f;

	/// <summary>Difference of the entry from which its time has nothing in common.</summary>
	public const float FullTimeDifference = 40f;

	/// <summary>Seconds after the start of the entry at which positions are compared once more.</summary>
	public const int AfterEntrySeconds = 8;

	/// <summary>Distance up to which two rounds are the same pattern (checked on eight Mirage games, not pro ones: four of
	/// five such pairs are the same kind of round against three of ten in general; above 0.60 that fades).</summary>
	public const double SimilarRounds = 0.55;

	/// <summary>Most rounds of one kind compared with each other; the newest are kept.</summary>
	public const int MaxGroupRounds = 400;

	/// <summary>Players of the side that should be alive at the entry of the round shown.</summary>
	public const int ModelPlayers = 4;

	/// <summary>What fewer living players cost a round when the one to show is picked.</summary>
	public const double FewPlayersPenalty = 0.15;

	/// <summary>What rivals on an eco cost it: such a round shows little of the plan.</summary>
	public const double WeakRivalPenalty = 0.15;

	/// <summary>What missing lineups cost it.</summary>
	public const double MissingLineupsPenalty = 0.10;

	#endregion

	#region Which grenades matter

	/// <summary>Landing closer than this to the throw is a grenade dropped at the feet.</summary>
	public const float MinThrowDistance = 400f;

	/// <summary>Share of rounds from which a smoke or a fire is a repeated one (estimate).</summary>
	public const double RepeatedShare = 0.4;

	/// <summary>The same for a flash or an HE, which also have to work (estimate).</summary>
	public const double RepeatedEffectShare = 0.5;

	/// <summary>Distance from the target of the phase at which a smoke matters (estimate).</summary>
	public const float SmokeTargetRadius = 1200f;

	/// <summary>Average blinded rivals of a repeated flash (estimate).</summary>
	public const double RepeatedBlinded = 0.5;

	/// <summary>Seconds after a flash in which a blinded rival has to die.</summary>
	public const float FlashKillSeconds = 3f;

	/// <summary>Damage of a fire that matters by itself (estimate).</summary>
	public const int FireDamage = 20;

	/// <summary>Distance from the bomb at which a fire stops the defuse.</summary>
	public const float FireBombRadius = 250f;

	/// <summary>Damage of an HE that matters by itself (estimate).</summary>
	public const int FragDamage = 30;

	/// <summary>Average damage of a repeated HE (estimate).</summary>
	public const double RepeatedFragDamage = 20;

	/// <summary>Distance from the bomb at which a smoke covers it.</summary>
	public const float SmokeBombRadius = 300f;

	/// <summary>Most grenades of one step.</summary>
	public const int MaxStepThrows = 4;

	/// <summary>Most grenades of one tactic.</summary>
	public const int MaxTacticThrows = 14;

	#endregion

	#region Grenades worth learning

	/// <summary>Degrees around the typical view angles within which a lineup is the same one (estimate).</summary>
	public const float LineupDegrees = 3f;

	/// <summary>Share of the throws of a group that have to use the same lineup (estimate).</summary>
	public const double SameLineupShare = 0.6;

	/// <summary>Average rivals blinded by a flash worth learning (estimate).</summary>
	public const double NadeBlinded = 0.4;

	/// <summary>Average damage of an HE worth learning (estimate).</summary>
	public const double NadeFragDamage = 20;

	/// <summary>Average damage of a fire worth learning wherever it lands (estimate).</summary>
	public const double NadeFireDamage = 10;

	/// <summary>Horizontal speed below which a throw counts as standing, in units per second (estimate).</summary>
	public const float StandingSpeed = 15f;

	/// <summary>Horizontal speed up to which a throw counts as walking (estimate).</summary>
	public const float WalkingSpeed = 135f;

	#endregion
}
