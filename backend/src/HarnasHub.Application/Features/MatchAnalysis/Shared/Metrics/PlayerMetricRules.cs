namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;

/// <summary>Minimum samples, windows and distances of the metrics. Everything here is a starting estimate to calibrate
/// (the trade window and flash threshold live in their analyzers).</summary>
public static class PlayerMetricRules
{
	#region Public Fields

	/// <summary>Horizontal world units within which a teammate counts as close enough to trade.</summary>
	public const float SupportRadius = 700f;

	/// <summary>Largest height difference at which a teammate still counts as close (walls are not considered).</summary>
	public const float SupportHeight = 200f;

	/// <summary>A death at most this many seconds after freeze end is early.</summary>
	public const float EarlyDeathSeconds = 30f;

	/// <summary>Seconds after gaining a man advantage in which a death counts against the player.</summary>
	public const float AdvantageWindowSeconds = 10f;

	/// <summary>Seconds after a blinding in which the blinded enemy's death is credited to the flash.</summary>
	public const float FlashKillSeconds = 3f;

	/// <summary>Largest gap between a flash detonation and a blinding for them to be the same flash.</summary>
	public const float FlashLinkSeconds = 0.5f;

	#endregion

	#region Public Methods

	/// <summary>Smallest sample <paramref name="id"/> is shown for.</summary>
	public static int MinimumSample(PlayerMetricId id) => id switch
	{
		PlayerMetricId.OpeningInvolvement or PlayerMetricId.Kast or PlayerMetricId.EarlyDeaths or PlayerMetricId.Adr => 100,
		PlayerMetricId.FullBuyDifferential => 60,
		PlayerMetricId.TradedDeaths or PlayerMetricId.IsolatedDeaths or PlayerMetricId.EnemiesPerFlash or PlayerMetricId.FlashToKill
			or PlayerMetricId.TeamBlindsPerFlash or PlayerMetricId.AwpDifferential or PlayerMetricId.UnusedGrenadeValue => 40,
		PlayerMetricId.OpeningSuccess or PlayerMetricId.TradeOpportunitiesUsed or PlayerMetricId.DeathsAfterAdvantage
			or PlayerMetricId.RepeatedDeathZone or PlayerMetricId.LibraryGrenades => 30,
		PlayerMetricId.PostPlant or PlayerMetricId.Retake => 25,
		PlayerMetricId.Clutches => 20,
		_ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
	};

	/// <summary>In-game price of a grenade by its short weapon name.</summary>
	public static int GrenadePrice(string name) => name switch
	{
		"flashbang" => 200,
		"hegrenade" or "smokegrenade" => 300,
		"molotov" => 400,
		"incgrenade" => 500,
		"decoy" => 50,
		_ => 0
	};

	#endregion
}
