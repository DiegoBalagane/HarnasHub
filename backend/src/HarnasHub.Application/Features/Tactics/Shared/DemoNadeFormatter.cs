#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Grenade labels and duplicate detection for grenades that go from a demo into a tactic / the nade library.</summary>
public static class DemoNadeFormatter
{
	#region Constants

	/// <summary>Two landings closer than this (in radar fractions, ~2% of the radar) count as the same lineup.</summary>
	public const float DuplicateLandingDistance = 0.02f;

	#endregion

	#region Public Methods

	/// <summary>Short label of a grenade type as shown in descriptions, e.g. "HE" for <see cref="GrenadeType.Frag"/>.</summary>
	public static string Label(GrenadeType type) => type switch
	{
		GrenadeType.Smoke => "Smoke",
		GrenadeType.Flash => "Flash",
		GrenadeType.Molotov => "Molotov",
		GrenadeType.Frag => "HE",
		_ => type.ToString()
	};

	/// <summary>Seconds as "m:ss", e.g. 14.7 → "0:14".</summary>
	public static string FormatTime(float seconds)
	{
		var whole = (int)Math.Max(0f, MathF.Floor(seconds));
		return $"{whole / 60}:{whole % 60:00}";
	}

	/// <summary>Finds an existing entry of the same map, type and side (or with no side recorded) whose landing pin lies within
	/// <see cref="DuplicateLandingDistance"/> of the given point (the nearest one if several); null if none.</summary>
	public static NadeEntry? FindDuplicate(IEnumerable<NadeEntry> entries, MapName mapName, GrenadeType type, MapSide side, float landX, float landY)
	{
		NadeEntry? best = null;
		var bestDistance = DuplicateLandingDistance * DuplicateLandingDistance;

		foreach (var entry in entries)
		{
			if (entry.MapName != mapName || entry.Type != type || (entry.Side is { } entrySide && entrySide != side) ||
				entry.LandingX is not { } x || entry.LandingY is not { } y)
			{
				continue;
			}

			var dx = x - landX;
			var dy = y - landY;
			var distance = dx * dx + dy * dy;

			if (distance <= bestDistance)
			{
				bestDistance = distance;
				best = entry;
			}
		}

		return best;
	}

	#endregion
}
