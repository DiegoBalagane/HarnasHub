#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Links blinds and utility hits of a timeline to the grenade that caused them.</summary>
public sealed class ThrowEffects
{
	#region Private Fields

	// Slack around a detonation or the end of a fire.
	private const float HitTolerance = 0.5f;

	private readonly Dictionary<int, (int Enemies, int Mates)> _blinds = [];
	private readonly Dictionary<int, int> _damage = [];
	private readonly bool _hitsCollected;

	#endregion

	#region Constructors

	/// <summary>Links everything once, so each grenade can be asked about afterwards.</summary>
	public ThrowEffects(DemoTimeline timeline)
	{
		_hitsCollected = timeline.UtilityHits is not null;
		var grenades = timeline.Grenades
			.Where(g => g.ThrowerSteamId64 is not null && g.DetonationSecond is not null)
			.ToLookup(g => (g.RoundNumber, g.ThrowerSteamId64!.Value));
		LinkBlinds(timeline, grenades);
		LinkHits(timeline, grenades);
	}

	#endregion

	#region Public Methods

	/// <summary>Players a flash blinded; both null for other types or a flash that cannot be linked.</summary>
	public (int? Enemies, int? Mates) Blinded(DemoGrenade grenade)
	{
		if (grenade.Type != DemoGrenadeType.Flash || grenade.ThrowerSteamId64 is null || grenade.DetonationSecond is null)
		{
			return (null, null);
		}

		var (enemies, mates) = _blinds.GetValueOrDefault(grenade.Id);
		return (enemies, mates);
	}

	/// <summary>Damage to enemies of an HE or fire grenade; null for other types or when it was not collected.</summary>
	public int? Damage(DemoGrenade grenade) =>
		_hitsCollected && (grenade.Type == DemoGrenadeType.HighExplosive || IsFire(grenade.Type))
			&& grenade.ThrowerSteamId64 is not null && grenade.DetonationSecond is not null
			? _damage.GetValueOrDefault(grenade.Id)
			: null;

	#endregion

	#region Private Methods

	private static bool IsFire(DemoGrenadeType type) => type is DemoGrenadeType.Molotov or DemoGrenadeType.Incendiary;

	private void LinkBlinds(DemoTimeline timeline, ILookup<(int, long), DemoGrenade> grenades)
	{
		foreach (var blind in timeline.Blinds)
		{
			if (blind.Attacker.SteamId64 == blind.Victim.SteamId64 || blind.DurationSeconds < FlashAnalyzer.MinCountedSeconds)
			{
				continue;
			}

			var flash = grenades[(blind.RoundNumber, blind.Attacker.SteamId64)]
				.Where(g => g.Type == DemoGrenadeType.Flash
					&& Math.Abs(blind.SecondsIntoRound - g.DetonationSecond!.Value) <= PlayerMetricRules.FlashLinkSeconds)
				.MinBy(g => Math.Abs(blind.SecondsIntoRound - g.DetonationSecond!.Value));
			if (flash is null)
			{
				continue;
			}

			var (enemies, mates) = _blinds.GetValueOrDefault(flash.Id);
			_blinds[flash.Id] = blind.IsTeamFlash ? (enemies, mates + 1) : (enemies + 1, mates);
		}
	}

	private void LinkHits(DemoTimeline timeline, ILookup<(int, long), DemoGrenade> grenades)
	{
		if (timeline.UtilityHits is not { } hits)
		{
			return;
		}

		var tracks = timeline.Positions.ToLookup(t => (t.RoundNumber, t.SteamId64));
		foreach (var hit in hits.Where(h => !h.IsTeamHit))
		{
			var thrown = grenades[(hit.RoundNumber, hit.ThrowerSteamId64)];
			var source = hit.Kind == DemoUtilityKind.HighExplosive
				? thrown
					.Where(g => g.Type == DemoGrenadeType.HighExplosive
						&& Math.Abs(hit.SecondsIntoRound - g.DetonationSecond!.Value) <= HitTolerance)
					.MinBy(g => Math.Abs(hit.SecondsIntoRound - g.DetonationSecond!.Value))
				: Burning(thrown, hit, tracks[(hit.RoundNumber, hit.VictimSteamId64)]);
			if (source is not null)
			{
				_damage[source.Id] = _damage.GetValueOrDefault(source.Id) + hit.Damage;
			}
		}
	}

	// Of several fires burning at once, the one nearest to the victim; without a position, the newest one.
	private static DemoGrenade? Burning(IEnumerable<DemoGrenade> thrown, DemoUtilityHit hit, IEnumerable<DemoPlayerTrack> victim)
	{
		var burning = thrown
			.Where(g => IsFire(g.Type)
				&& hit.SecondsIntoRound >= g.DetonationSecond!.Value - HitTolerance
				&& hit.SecondsIntoRound <= g.DetonationSecond!.Value + GrenadeLifetimes.EffectSeconds(g.Type) + HitTolerance)
			.ToList();
		if (burning.Count <= 1)
		{
			return burning.FirstOrDefault();
		}

		var second = (int)MathF.Floor(hit.SecondsIntoRound);
		var position = victim.Select(t => t.At(second)).FirstOrDefault(s => s is not null);
		return position is null
			? burning.MaxBy(g => g.DetonationSecond)
			: burning.MinBy(g => g.Landing is { } land
				? Math.Pow(land.WorldX - position.WorldX, 2) + Math.Pow(land.WorldY - position.WorldY, 2)
				: double.MaxValue);
	}

	#endregion
}
