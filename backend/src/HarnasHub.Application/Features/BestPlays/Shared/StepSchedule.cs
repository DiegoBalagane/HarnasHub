namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Turns the phases of a round into the moments shown to the user.</summary>
public static class StepSchedule
{
	#region Private Fields

	// Most important first; the setup and the end of the round are never dropped.
	private static readonly PlayPhase[] Importance =
	[
		PlayPhase.ExecuteA, PlayPhase.ExecuteB, PlayPhase.Hold, PlayPhase.Plant, PlayPhase.Retake, PlayPhase.Rotation,
		PlayPhase.MidControl, PlayPhase.MapControl, PlayPhase.PostPlant
	];

	#endregion

	#region Public Methods

	/// <summary>The setup, the phases without the ones too close to a more important one, a moment inside a long wait
	/// before the entry and the end of the round.</summary>
	public static List<PhaseStart> Arrange(RoundPhases phases, int setupSecond, float duration)
	{
		var kept = new List<PhaseStart>();
		foreach (var start in phases.Starts.OrderBy(s => Array.IndexOf(Importance, s.Phase)).ThenBy(s => s.Second))
		{
			if (start.Second > setupSecond && kept.All(k => Math.Abs(k.Second - start.Second) >= BestPlaysRules.StepGapSeconds))
			{
				kept.Add(start);
			}
		}

		var before = kept.Where(s => s.Second < phases.EntryStart).Select(s => s.Second).Append(setupSecond).Max();
		if (phases.EntryStart - before > BestPlaysRules.LongGapSeconds)
		{
			kept.Add(new PhaseStart(PlayPhase.MapControl, before + (phases.EntryStart - before) / 2));
		}

		var steps = kept
			.OrderBy(s => Array.IndexOf(Importance, s.Phase))
			.ThenBy(s => s.Second)
			.Take(BestPlaysRules.MaxSteps - 2)
			.Append(new PhaseStart(PlayPhase.Setup, setupSecond))
			.OrderBy(s => s.Second)
			.ToList();

		if (duration - steps[^1].Second > BestPlaysRules.EndGapSeconds)
		{
			steps.Add(new PhaseStart(PlayPhase.Other, (int)MathF.Floor(duration - 1f)));
		}

		return steps;
	}

	/// <summary>Index of the moment something at <paramref name="second"/> belongs to: the last one that had started, the
	/// first one for anything earlier.</summary>
	public static int IndexAt(IReadOnlyList<PhaseStart> steps, float second)
	{
		var index = 0;
		for (var i = 1; i < steps.Count && steps[i].Second <= second; i++)
		{
			index = i;
		}

		return index;
	}

	#endregion
}
