#region Usings

using System.Numerics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Common.Maps;

/// <summary>What a zone is, so code can ask "was this on a bombsite" without knowing callout names.</summary>
public enum MapZoneKind
{
	BombsiteA = 0,
	BombsiteB = 1,
	Mid = 2,
	TSpawn = 3,
	CTSpawn = 4,
	Callout = 5
}

/// <summary>A named map area as a polygon of radar fractions in [0,1] (same convention as <c>DemoPosition.RadarX/Y</c>).</summary>
public sealed record MapZone(string Name, MapZoneKind Kind, IReadOnlyList<(float X, float Y)> Polygon)
{
	/// <summary>Whether the radar point lies inside this zone's polygon (even-odd ray casting; edges count as inside
	/// only incidentally, which is irrelevant at the precision these polygons have).</summary>
	public bool Contains(float x, float y)
	{
		var inside = false;
		var count = Polygon.Count;

		for (int i = 0, j = count - 1; i < count; j = i++)
		{
			var (xi, yi) = Polygon[i];
			var (xj, yj) = Polygon[j];

			var crosses = (yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi;
			if (crosses)
			{
				inside = !inside;
			}
		}

		return inside;
	}

	/// <summary>How far the point is from this zone, 0 inside it. <paramref name="width"/> and <paramref name="height"/>
	/// stretch the fractions back to the radar's shape, so the result is in the same units as those two.</summary>
	public float DistanceTo(float x, float y, float width, float height)
	{
		if (Contains(x, y))
		{
			return 0f;
		}

		var nearest = float.MaxValue;
		var count = Polygon.Count;

		for (int i = 0, j = count - 1; i < count; j = i++)
		{
			var start = new Vector2(Polygon[j].X * width, Polygon[j].Y * height);
			var edge = new Vector2(Polygon[i].X * width, Polygon[i].Y * height) - start;
			var point = new Vector2(x * width, y * height);
			var along = Math.Clamp(Vector2.Dot(point - start, edge) / edge.LengthSquared(), 0f, 1f);

			nearest = Math.Min(nearest, Vector2.Distance(point, start + edge * along));
		}

		return nearest;
	}
}

/// <summary>Pure lookup of which named zone a radar point falls into, per map. Zones are hand-estimated (see
/// <see cref="MapZoneData"/>), so they are good enough for "which site / which part of the map" aggregates, not for
/// exact callouts. A map without zones simply resolves nothing — every caller must treat a null zone as "unknown".</summary>
public static class MapZones
{
	#region Private Fields

	/// <summary>How far from a zone a point still counts as "around it", as a share of the radar's longer side.</summary>
	private const float NearbyReach = 0.12f;

	#endregion

	#region Public Methods

	/// <summary>Every zone defined for <paramref name="map"/>, bombsites and spawns first; empty when the map has none
	/// (or its positions can't be trusted to line up with the radar yet).</summary>
	public static IReadOnlyList<MapZone> For(MapName map) =>
		MapZoneData.Zones.TryGetValue(map, out var zones) && MapZoneData.PositionsAlignWithRadar(map) ? zones : [];

	/// <summary>Whether <paramref name="map"/> has usable zones.</summary>
	public static bool HasZones(MapName map) => For(map).Count > 0;

	/// <summary>The first zone containing the point (bombsites and spawns win over broader callouts), or null.</summary>
	public static MapZone? Find(MapName map, float radarX, float radarY) =>
		For(map).FirstOrDefault(zone => zone.Contains(radarX, radarY));

	/// <summary>The zone under a point picked by hand on the shipped radar image, or null. The polygons are drawn on those
	/// images, so this works on every map, including the ones whose demo positions don't line up with the image.</summary>
	public static MapZone? FindOnImage(MapName map, float? radarX, float? radarY) =>
		radarX is { } x && radarY is { } y && MapZoneData.Zones.TryGetValue(map, out var zones)
			? zones.FirstOrDefault(zone => zone.Contains(x, y))
			: null;

	/// <summary>The zone closest to a point picked on the radar image, or null when even that one is too far to describe
	/// the spot. A point inside a zone resolves to the same zone as <see cref="FindOnImage"/>.</summary>
	public static MapZone? FindNearestOnImage(MapName map, float radarX, float radarY)
	{
		if (!MapZoneData.Zones.TryGetValue(map, out var zones))
		{
			return null;
		}

		var (width, height) = MapZoneData.ImageSizes[map];
		var nearest = zones
			.Select(zone => (Zone: zone, Distance: zone.DistanceTo(radarX, radarY, width, height)))
			.MinBy(candidate => candidate.Distance);

		return nearest.Distance <= NearbyReach * Math.Max(width, height) ? nearest.Zone : null;
	}

	/// <summary>Same as <see cref="Find(MapName, float, float)"/>, tolerating a missing map or position.</summary>
	public static MapZone? Find(MapName? map, float? radarX, float? radarY) =>
		map is { } m && radarX is { } x && radarY is { } y ? Find(m, x, y) : null;

	#endregion
}
