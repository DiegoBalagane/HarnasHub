#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Ai;

/// <summary>The T and CT numbers of one map — deliberately without players and ready-made sentences.</summary>
public record AiOpponentMap(MapName Map, TSideTendenciesDto T, CtSideTendenciesDto Ct);

/// <summary>Pure flattening of tendencies into metrics. Anonymity comes from what it is given: none of these types carries a
/// player, and every part of an id is an enum name or a setup label.</summary>
public static class AiOpponentInputBuilder
{
	#region Public Methods

	/// <summary>Metrics with a sample of at least <see cref="AntiStratRules.MinRounds"/>.</summary>
	public static AiOpponentInput Build(IReadOnlyList<AiOpponentMap> maps, EconomyTendenciesDto economy)
	{
		var metrics = new List<AiOpponentMetric>();

		void Add(string id, int count, int sample)
		{
			if (sample >= AntiStratRules.MinRounds && metrics.All(m => m.Id != id))
			{
				metrics.Add(new AiOpponentMetric(id, count, sample, TendencyConfidence.For(sample)));
			}
		}

		foreach (var map in maps.OrderBy(m => m.Map))
		{
			AddT(map.Map.ToString(), map.T, Add);
			AddCt(map.Map.ToString(), map.Ct, Add);
		}

		foreach (var buy in economy.Buys.Where(b => IsName<BuyType>(b.Buy)))
		{
			Add($"Economy:Buy:{buy.Buy}", buy.Wins, buy.Rounds);
		}

		var after = economy.AfterLostPistolBuys.Sum(s => s.Count);
		foreach (var share in economy.AfterLostPistolBuys.Where(s => IsName<BuyType>(s.Label)))
		{
			Add($"Economy:AfterLostPistol:{share.Label}", share.Count, after);
		}

		return new AiOpponentInput(metrics);
	}

	#endregion

	#region Private Methods

	private static void AddT(string map, TSideTendenciesDto t, Action<string, int, int> add)
	{
		void Shares(string name, List<TendencyShareDto> shares, Func<string, bool> allowed)
		{
			var sample = shares.Sum(s => s.Count);
			foreach (var share in shares.Where(s => allowed(s.Label)))
			{
				add($"{map}:T:{name}:{share.Label}", share.Count, sample);
			}
		}

		Shares("Target", t.Targets, IsName<MapArea>);
		Shares("Timing", t.ExecTiming, label => label is "Fast" or "Mid" or "Late");
		Shares("PistolTarget", t.Pistol.TPistolTargets, IsName<MapArea>);

		// Several clusters can share a type and area; the most repeated one comes first and wins.
		foreach (var cluster in t.GrenadeClusters.OrderByDescending(c => c.Rounds))
		{
			if (IsName<DemoGrenadeType>(cluster.Type) && cluster.Area is { } area && IsName<MapArea>(area))
			{
				add($"{map}:T:Grenade:{cluster.Type}:{area}", cluster.Rounds, t.Rounds);
			}
		}
	}

	private static void AddCt(string map, CtSideTendenciesDto ct, Action<string, int, int> add)
	{
		foreach (var setup in ct.Setups.Where(s => IsSetup(s.Label)))
		{
			add($"{map}:CT:Setup:{setup.Label}", setup.Count, ct.SetupRounds);
		}

		foreach (var stack in ct.Stacks.Where(s => IsName<MapArea>(s.Label)))
		{
			add($"{map}:CT:Stack:{stack.Label}", stack.Count, ct.SetupRounds);
		}

		var awpKills = ct.AwpAreas.Sum(a => a.Count);
		foreach (var area in ct.AwpAreas.Where(a => IsName<MapArea>(a.Label)))
		{
			add($"{map}:CT:AwpArea:{area.Label}", area.Count, awpKills);
		}

		add($"{map}:CT:EarlyKill", ct.EarlyKillRounds, ct.Rounds);
		add($"{map}:CT:Retake", ct.Retakes, ct.PostPlantRounds);
		add($"{map}:CT:Save", ct.Saves, ct.PostPlantRounds);
		add($"{map}:CT:RetakeWon", ct.RetakesWon, ct.Retakes);
	}

	private static bool IsName<T>(string label) where T : struct, Enum => Enum.GetNames<T>().Contains(label);

	private static bool IsSetup(string label) => label.All(c => char.IsAsciiDigit(c) || c is 'A' or 'M' or 'B' or '-');

	#endregion
}
