#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;

#endregion

namespace HarnasHub.Application.Features.Stats.Shared;

/// <summary>The one place that turns a demo player's totals into the columns of a <see cref="PlayerMatchStat"/> row.</summary>
public static class DemoStatWriter
{
	#region Public Methods

	/// <summary>Overwrites every demo-derived number of the row; identity columns and death positions stay as they are.</summary>
	public static void WriteNumbers(PlayerMatchStat row, DemoPlayerStats player, PlayerStatCalculator.ComputedStats computed)
	{
		row.Kills = player.Kills;
		row.Deaths = player.Deaths;
		row.Assists = player.Assists;
		row.Adr = computed.Adr;
		row.HeadshotPercentage = computed.HeadshotPercentage;
		row.Rating = computed.Rating;
		row.KastPercentage = computed.KastPercentage;
		row.EntryKills = player.EntryKills;
		row.EntryDeaths = player.EntryDeaths;
		row.MultiKill2K = player.MultiKillRounds.GetValueOrDefault(2);
		row.MultiKill3K = player.MultiKillRounds.GetValueOrDefault(3);
		row.MultiKill4K = player.MultiKillRounds.GetValueOrDefault(4);
		row.MultiKill5K = player.MultiKillRounds.GetValueOrDefault(5);
		row.UtilityDamage = player.UtilityDamage;
		row.FlashAssists = player.FlashAssists;
	}

	/// <summary>The stored form of death positions; null when there are none.</summary>
	public static string? DeathPositionsJson(IEnumerable<DeathPositionDto> positions)
	{
		var list = positions.ToList();
		return list.Count == 0 ? null : JsonSerializer.Serialize(list);
	}

	#endregion
}
