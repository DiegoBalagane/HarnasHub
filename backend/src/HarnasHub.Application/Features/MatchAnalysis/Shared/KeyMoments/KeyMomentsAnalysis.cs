namespace HarnasHub.Application.Features.MatchAnalysis.Shared.KeyMoments;

/// <summary>Our death nobody avenged and the chance it cost, as a fraction.</summary>
public record UntradedDeath(string MomentId, double Lost);

/// <summary>Everything computed for a match, before anything a coach unticked is taken out.</summary>
public record KeyMomentsAnalysis(
	IReadOnlyList<KeyMomentDto> Moments,
	IReadOnlyList<int> WinnableRounds,
	IReadOnlyList<UntradedDeath> UntradedDeaths,
	int RatedRounds)
{
	#region Public Methods

	/// <summary>The content without the <paramref name="hidden"/> moments. Their rounds and deaths leave the summaries too,
	/// so a summary never gives away what was unticked.</summary>
	public KeyMomentsContentDto Without(IReadOnlySet<string> hidden)
	{
		var hiddenRounds = Moments.Where(m => hidden.Contains(m.Id)).Select(m => m.RoundNumber).ToHashSet();
		var deaths = UntradedDeaths.Where(d => !hidden.Contains(d.MomentId)).ToList();

		return new KeyMomentsContentDto(
			Moments.Where(m => !hidden.Contains(m.Id)).ToList(),
			WinnableRounds.Where(r => !hiddenRounds.Contains(r)).ToList(),
			deaths.Count == 0
				? null
				: $"Śmierci bez pomszczenia: {deaths.Count}. Łącznie zabrały {Math.Round(deaths.Sum(d => d.Lost) * 100):0} p.p. szansy (suma ze wszystkich rund).");
	}

	#endregion
}
