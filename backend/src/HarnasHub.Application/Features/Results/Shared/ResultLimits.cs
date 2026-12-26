namespace HarnasHub.Application.Features.Results.Shared;

/// <summary>Bounds of the values a coach types into a result.</summary>
public static class ResultLimits
{
	/// <summary>Far above any overtime; it only stops typos.</summary>
	public const int MaxScore = 99;
}
