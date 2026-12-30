#region Usings

using HarnasHub.Application.Common.Maps;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Names a lineup from its type and the map zones it goes from and to, e.g. "Dymna: T Spawn → Mid", for entries
/// whose author gave no name. There is no "was generated" column: a stored title equal to what would be generated
/// for the entry counts as automatic and follows later changes of type and spots.</summary>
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

		var label = TypeLabel(type);
		var from = MapZones.FindOnImage(map, throwX, throwY)?.Name;
		var to = MapZones.FindOnImage(map, landX, landY)?.Name;

		return (from, to) switch
		{
			(not null, not null) => $"{label}: {from} → {to}",
			(null, not null) => $"{label} na {to}",
			(not null, null) => $"{label} z {from}",
			_ => $"{label} ({map})"
		};
	}

	/// <summary>Whether the entry's title is the generated one.</summary>
	public static bool IsAutomatic(NadeEntry entry) =>
		entry.Title == Resolve(null, entry.MapName, entry.Type, entry.ThrowX, entry.ThrowY, entry.LandingX, entry.LandingY);

	#endregion

	#region Private Methods

	private static string TypeLabel(GrenadeType type) => type switch
	{
		GrenadeType.Smoke => "Dymna",
		GrenadeType.Flash => "Flasha",
		GrenadeType.Molotov => "Molotov",
		GrenadeType.Frag => "HE",
		_ => "Granat"
	};

	#endregion
}
