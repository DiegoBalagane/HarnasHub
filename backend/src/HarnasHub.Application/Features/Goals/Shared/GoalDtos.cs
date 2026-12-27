namespace HarnasHub.Application.Features.Goals.Shared;

/// <summary>A goal with its progress: <paramref name="Values"/> are the watched numbers of the latest matches, oldest first,
/// and <paramref name="MetCount"/> of them reach <paramref name="Target"/>.</summary>
public record PlayerGoalDto(
	Guid Id,
	Guid UserId,
	string Metric,
	double Target,
	int Matches,
	int MetCount,
	List<double> Values);
