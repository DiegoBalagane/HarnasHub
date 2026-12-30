#region Usings

using HarnasHub.Application.Common.Maps;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Names a lineup from its type and the map zones it goes from and to, e.g. "Dymna: T Spawn → Mid", for entries
/// whose author gave no name. A spot outside every zone is named after the closest one ("okolice Mid"), unless that one
/// is too far to say anything. There is no "was generated" column: a stored title equal to what would be generated for
/// the entry counts as automatic and follows later changes of type and spots.</summary>
public static class NadeNaming
{
	#region Public Methods

	/// <summary>The author's own title, or the generated one when it is empty.</summary>
	public static string Resolve(
		string? title, MapName map, GrenadeType type, float? throwX, float? throwY, float? landX, float? landY)
	{
		if (!string.IsNullOrWhiteSpace(title))
		{
			return title.Trim();
		}

		return Generate(map, type, Locate(map, throwX, throwY), Locate(map, landX, landY));
	}

	/// <summary>Whether the entry's title is the generated one, including names generated before spots outside the zones
	/// were named after their surroundings.</summary>
	public static bool IsAutomatic(NadeEntry entry)
	{
		var current = Resolve(
			null, entry.MapName, entry.Type, entry.ThrowX, entry.ThrowY, entry.LandingX, entry.LandingY);
		var exactZonesOnly = Generate(
			entry.MapName,
			entry.Type,
			Exact(entry.MapName, entry.ThrowX, entry.ThrowY),
			Exact(entry.MapName, entry.LandingX, entry.LandingY));

		return entry.Title == current || entry.Title == exactZonesOnly;
	}

	#endregion

	#region Private Methods

	private static string Generate(MapName map, GrenadeType type, Spot? from, Spot? to)
	{
		var label = TypeLabel(type);

		return (from, to) switch
		{
			({ } start, { } end) => $"{label}: {Describe(start)} → {Describe(end)}",
			(null, { IsNearby: false } end) => $"{label} na {end.Zone}",
			(null, { IsNearby: true } end) => $"{label} w okolice {end.Zone}",
			({ IsNearby: false } start, null) => $"{label} z {start.Zone}",
			({ IsNearby: true } start, null) => $"{label} z okolic {start.Zone}",
			_ => $"{label} ({map})"
		};
	}

	private static Spot? Exact(MapName map, float? x, float? y) =>
		MapZones.FindOnImage(map, x, y) is { } zone ? new Spot(zone.Name, false) : null;

	private static Spot? Locate(MapName map, float? x, float? y)
	{
		if (Exact(map, x, y) is { } exact)
		{
			return exact;
		}

		return x is { } pointX && y is { } pointY && MapZones.FindNearestOnImage(map, pointX, pointY) is { } zone
			? new Spot(zone.Name, true)
			: null;
	}

	private static string Describe(Spot spot) => spot.IsNearby ? $"okolice {spot.Zone}" : spot.Zone;

	private static string TypeLabel(GrenadeType type) => type switch
	{
		GrenadeType.Smoke => "Dymna",
		GrenadeType.Flash => "Flasha",
		GrenadeType.Molotov => "Molotov",
		GrenadeType.Frag => "HE",
		_ => "Granat"
	};

	#endregion

	#region Private Types

	private readonly record struct Spot(string Zone, bool IsNearby);

	#endregion
}
