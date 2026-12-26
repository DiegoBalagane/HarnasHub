#region Usings

using ErrorOr;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Stats.RecalculateDemoStats;

/// <summary>Recomputes the stored statistics of demo-imported rows from the matches' stored timelines. Runs only when
/// asked for; with <paramref name="Apply"/> false nothing is written and the report shows what would change.</summary>
public record RecalculateDemoStatsCommand(bool Apply) : IRequest<ErrorOr<RecalculateDemoStatsDto>>;

/// <summary>Outcome of one recalculation run.</summary>
public record RecalculateDemoStatsDto(
	bool Applied,
	int MatchesChecked,
	IReadOnlyList<RecalculatedStatDto> Changes,
	IReadOnlyList<SkippedRecalculationDto> Skipped,
	IReadOnlyList<RecalculatedMatchDto> Matches);

/// <summary>Names a match listed in the report.</summary>
public record RecalculatedMatchDto(Guid MatchResultId, string Opponent, DateTime PlayedAtUtc);

/// <summary>One stat row whose numbers differ from what the stored timeline gives.</summary>
public record RecalculatedStatDto(
	Guid MatchResultId,
	Guid StatId,
	double? OldKast,
	double NewKast,
	double OldRating,
	double NewRating,
	int OldKills,
	int NewKills,
	int OldDeaths,
	int NewDeaths,
	int? OldAssists,
	int NewAssists,
	int? OldEntryKills,
	int NewEntryKills,
	int? OldEntryDeaths,
	int NewEntryDeaths,
	string PlayerName = "");

/// <summary>A match or row left untouched, and why.</summary>
public record SkippedRecalculationDto(Guid MatchResultId, Guid? StatId, string Reason, string? PlayerName = null);
