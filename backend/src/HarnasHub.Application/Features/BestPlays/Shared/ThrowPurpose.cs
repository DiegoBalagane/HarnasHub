#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What the team was doing when a grenade flew.</summary>
public enum ThrowMoment
{
	Other = 0,
	MidControl = 1,
	Entry = 2,
	Defence = 3
}

/// <summary>Says what a grenade is for. The sentence follows from where it lands and what it did, never from a guess
/// about what the players had in mind.</summary>
public static class ThrowPurpose
{
	#region Public Methods

	/// <summary>One sentence for a grenade landing at <paramref name="land"/>; <paramref name="bomb"/> is set once the bomb
	/// is down and <paramref name="flashKiller"/> names the player who killed a rival blinded by it.</summary>
	public static string Describe(
		GrenadeType type, MapSide side, Spot land, MapLayout layout, ThrowMoment moment, DemoBombSite? site, Spot? bomb, string? flashKiller)
	{
		var place = PlayTexts.Place(layout, land);
		return type switch
		{
			GrenadeType.Smoke => Smoke(side, land, layout, moment, site, bomb, place),
			GrenadeType.Flash => flashKiller is null
				? $"Oślepia rywali w: {place}."
				: $"Oślepia rywala, którego zabija {flashKiller}.",
			GrenadeType.Molotov => Fire(side, land, moment, bomb, place),
			_ => $"Zadaje obrażenia w: {place}."
		};
	}

	#endregion

	#region Private Methods

	private static string Smoke(
		MapSide side, Spot land, MapLayout layout, ThrowMoment moment, DemoBombSite? site, Spot? bomb, string place)
	{
		if (bomb is not null && bomb.DistanceTo(land) <= BestPlaysRules.SmokeBombRadius)
		{
			return side == MapSide.T ? "Zasłania bombę." : "Osłania rozbrajanie.";
		}

		if (moment == ThrowMoment.Entry && site is { } target)
		{
			var toRivals = layout.CtSpawn?.DistanceTo(land);
			return toRivals < layout.Site(target)?.DistanceTo(land)
				? "Odcina pomoc z CT."
				: $"Zasłania {place} na czas wejścia na {target}.";
		}

		return moment switch
		{
			ThrowMoment.MidControl => $"Zasłania {place} na czas zajęcia mida.",
			ThrowMoment.Defence => $"Opóźnia wejście przez {place}.",
			_ => $"Zasłania {place}."
		};
	}

	private static string Fire(MapSide side, Spot land, ThrowMoment moment, Spot? bomb, string place)
	{
		if (side == MapSide.T && bomb is not null && bomb.DistanceTo(land) <= BestPlaysRules.FireBombRadius)
		{
			return "Blokuje rozbrajanie.";
		}

		return moment switch
		{
			ThrowMoment.Entry => $"Wypala {place}, żeby nikt tam nie stał.",
			ThrowMoment.Defence => $"Zatrzymuje wejście przez {place}.",
			_ => $"Wypala {place}."
		};
	}

	#endregion
}
