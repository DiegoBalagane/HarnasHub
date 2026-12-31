#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared.Team;

// Won rounds by buy and by situation, the bomb and the AWP.
public static partial class TeamStatCalculator
{
	#region Private Methods

	private static void Rounds(RoundScope round, DemoTimeline timeline, AnalysisContext context, Dictionary<int, MapSide?> winners)
	{
		Buys(round);
		AfterPistol(round, timeline, context, winners);
		Bomb(round, timeline);
		Clutches(round);
		Awp(round);
	}

	private static void Buys(RoundScope round)
	{
		if (BuyTypeClassifier.IsPistolRound(round.Number))
		{
			round.Add(TeamMeasures.Pistol, round.Won);
		}

		var measure = round.Buy switch
		{
			BuyType.Full => TeamMeasures.FullBuy,
			BuyType.Force => TeamMeasures.Force,
			BuyType.Eco => TeamMeasures.Eco,
			BuyType.SemiEco => TeamMeasures.SemiEco,
			_ => null
		};
		if (measure is not null)
		{
			round.Add(measure, round.Won);
		}

		if (round.Buy is BuyType.Force or BuyType.Full && round.OpponentBuy is BuyType.Eco or BuyType.SemiEco)
		{
			round.Add(TeamMeasures.AgainstEco, round.Won);
		}
	}

	// The round right after a pistol round, told apart by how that pistol round went.
	private static void AfterPistol(RoundScope round, DemoTimeline timeline, AnalysisContext context, Dictionary<int, MapSide?> winners)
	{
		if (!BuyTypeClassifier.IsPistolRound(round.Number - 1)
			|| timeline.Rounds.FirstOrDefault(r => r.Number == round.Number - 1) is not { } pistol
			|| winners.GetValueOrDefault(pistol.Number) is not { } pistolWinner
			|| context.OurSide(pistol) is not { } pistolSide)
		{
			return;
		}

		round.Add(TeamMeasures.SecondRound, round.Won, pistolWinner == pistolSide ? TeamMeasures.AfterWin : TeamMeasures.AfterLoss);
	}

	private static void Bomb(RoundScope round, DemoTimeline timeline)
	{
		var plant = round.Facts.Round.BombPlant;
		if (round.Side == MapSide.CT)
		{
			if (plant is not null)
			{
				round.Add(TeamMeasures.Retake, round.Won);
			}

			return;
		}

		round.Add(TeamMeasures.PlantRate, plant is not null);
		if (plant is null)
		{
			return;
		}

		round.Add(TeamMeasures.AfterPlant, round.Won);
		round.Add(TeamMeasures.PlantTime, plant.SecondsIntoRound);
		if (MatchTimelineMapper.ResolveSite(plant, timeline.MapName) is { } site)
		{
			round.Add(TeamMeasures.PlantSite, site == DemoBombSite.A);
		}
	}

	private static void Clutches(RoundScope round)
	{
		foreach (var (side, _, versus) in ClutchAnalyzer.FirstPerSide(round.Facts.Round, round.Facts.Kills))
		{
			if (side == round.Side)
			{
				round.Add(TeamMeasures.Clutch, round.Won, versus >= 3 ? "1v3+" : $"1v{versus}");
			}
		}
	}

	private static void Awp(RoundScope round)
	{
		if (round.Buy != BuyType.Full || round.Economy is not { } economy)
		{
			return;
		}

		round.Add(TeamMeasures.AwpRounds, economy.Players.Any(p => p.Side == round.Side && p.PrimaryWeapon == "awp"));
	}

	#endregion
}
