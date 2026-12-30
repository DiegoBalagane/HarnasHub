#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Maps;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>The three parts of a map a round is described with.</summary>
public enum MapArea
{
	A = 0,
	B = 1,
	Mid = 2
}

/// <summary>Where the sites, mid and the CT spawn are in world units; a null centre is unknown (mid on Nuke).</summary>
public record MapLayout(MapName Map, Spot? A, Spot? B, Spot? Mid, Spot? CtSpawn)
{
	#region Private Fields

	// Ways to a site that lie closer to another centre in a straight line.
	private static readonly Dictionary<string, MapArea> Callouts = new(StringComparer.Ordinal)
	{
		["A Ramp"] = MapArea.A,
		["Palace"] = MapArea.A,
		["A Main"] = MapArea.A,
		["Donut"] = MapArea.A,
		["Apartments"] = MapArea.B,
		["Cave"] = MapArea.B,
		["Top Mid"] = MapArea.Mid
	};

	#endregion

	#region Public Methods

	/// <summary>The centre of a site.</summary>
	public Spot? Site(DemoBombSite site) => site == DemoBombSite.A ? A : B;

	/// <summary>Whether the point is on the site itself.</summary>
	public bool OnSite(Spot spot, DemoBombSite site) => Within(spot, site, BestPlaysRules.OnSiteRadius);

	/// <summary>Whether the point is on the site or right outside it.</summary>
	public bool NearSite(Spot spot, DemoBombSite site) => Within(spot, site, BestPlaysRules.NearSiteRadius);

	/// <summary>Whether the point is on mid.</summary>
	public bool OnMid(Spot spot) => IsMid(MapZones.Find(Map, spot.RadarX, spot.RadarY));

	/// <summary>The named zone of the point.</summary>
	public MapZone? Zone(Spot spot) => MapZones.Find(Map, spot.RadarX, spot.RadarY);

	/// <summary>The part of the map the point belongs to: the one its zone leads to, else the nearest known centre, height
	/// included so that Nuke's stacked sites differ. Null in the T spawn and far from everything.</summary>
	public MapArea? Area(Spot spot)
	{
		var zone = Zone(spot);
		if (zone?.Kind == MapZoneKind.TSpawn)
		{
			return null;
		}

		if (zone is not null && Callouts.TryGetValue(zone.Name, out var known))
		{
			return known;
		}

		var centres = new[] { (Area: MapArea.A, At: A), (Area: MapArea.B, At: B), (Area: MapArea.Mid, At: Mid) }
			.Where(c => c.At is not null)
			.ToList();
		if (centres.Count == 0)
		{
			return null;
		}

		var nearest = centres.MinBy(c => MathF.Pow(c.At!.DistanceTo(spot), 2) + MathF.Pow(c.At.Z - spot.Z, 2));
		return nearest.At!.DistanceTo(spot) <= BestPlaysRules.AreaRadius ? nearest.Area : null;
	}

	/// <summary>Whether a zone is mid; Mirage has its upper part drawn as a callout.</summary>
	public static bool IsMid(MapZone? zone) => zone is { Kind: MapZoneKind.Mid } or { Name: "Top Mid" };

	#endregion

	#region Private Methods

	private bool Within(Spot spot, DemoBombSite site, float radius) =>
		Site(site) is { } centre
		&& centre.DistanceTo(spot) <= radius
		&& MathF.Abs(centre.Z - spot.Z) <= BestPlaysRules.SiteHeight;

	#endregion
}

/// <summary>Finds the layout of a map in the demos themselves, because the zones are drawn by eye and Nuke has no sites.</summary>
public static class SiteLocator
{
	#region Private Fields

	// Radar distance at which a sample is as good as the zone centre itself.
	private const float CloseEnough = 0.004f;

	#endregion

	#region Public Methods

	/// <summary>A site is the median of its plants when there are enough of them, otherwise the player position nearest to
	/// the middle of its zone; mid is found the second way and the CT spawn is where they stood at the start.</summary>
	public static MapLayout Locate(MapName map, IReadOnlyList<KnownPlant> plants, IReadOnlyList<SideRound> rounds)
	{
		var plays = rounds.Select(r => r.Play).OfType<RoundPlay>().ToList();
		var starts = plays
			.SelectMany(p => p.Side == MapSide.CT ? p.Team : p.Enemies)
			.Select(p => p.At(0))
			.OfType<Spot>()
			.ToList();

		return new MapLayout(
			map,
			Site(DemoBombSite.A, MapZoneKind.BombsiteA),
			Site(DemoBombSite.B, MapZoneKind.BombsiteB),
			ZoneCentre(map, MapZoneKind.Mid, plays),
			starts.Count == 0 ? null : Median(starts));

		Spot? Site(DemoBombSite site, MapZoneKind kind)
		{
			var known = plants.Where(p => p.Site == site).Select(p => p.At).ToList();
			return known.Count >= BestPlaysRules.SitePlants ? Median(known) : ZoneCentre(map, kind, plays);
		}
	}

	#endregion

	#region Private Methods

	private static Spot Median(IReadOnlyList<Spot> spots)
	{
		float Middle(Func<Spot, float> of) => spots.Select(of).Order().ElementAt(spots.Count / 2);
		return new Spot(Middle(s => s.X), Middle(s => s.Y), Middle(s => s.Z), Middle(s => s.RadarX), Middle(s => s.RadarY));
	}

	private static Spot? ZoneCentre(MapName map, MapZoneKind kind, IReadOnlyList<RoundPlay> plays)
	{
		if (MapZones.For(map).FirstOrDefault(z => z.Kind == kind) is not { } zone)
		{
			return null;
		}

		var (x, y) = (zone.Polygon.Average(p => p.X), zone.Polygon.Average(p => p.Y));
		Spot? nearest = null;
		var best = float.MaxValue;
		foreach (var player in plays.SelectMany(p => p.Team.Concat(p.Enemies)))
		{
			for (var second = 0; second <= player.LastSecond; second++)
			{
				if (player.At(second) is not { } spot)
				{
					continue;
				}

				var distance = MathF.Sqrt(MathF.Pow(spot.RadarX - x, 2) + MathF.Pow(spot.RadarY - y, 2));
				if (distance < best)
				{
					(best, nearest) = (distance, spot);
					if (best <= CloseEnough)
					{
						return nearest;
					}
				}
			}
		}

		return nearest;
	}

	#endregion
}
