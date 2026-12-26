using HarnasHub.Application.Features.Stats.Shared;

namespace HarnasHub.Application.Features.Results.Shared;

/// <summary>One of the two groups a demo's round-1 sides split into, with the match score it would produce if this
/// is the coach's own team — computed the same way whichever group ends up picked, so switching the pick in the UI
/// is just switching which of these two the form displays. <paramref name="SteamIds"/> travels back on <c>AddResultCommand</c>
/// so the server knows exactly which analysed players to import a stat line for once this group is picked.</summary>
public record DemoTeamPreviewDto(IReadOnlyList<string> PlayerNames, IReadOnlyList<string> SteamIds, int OurScore, int OpponentScore);

/// <summary>One demo participant's raw totals, carried back to the client so a later <c>AddResult</c> call can save a
/// stat line for them without re-uploading the (possibly 100-300MB) demo file a second time.</summary>
public record AnalyzedDemoPlayerDto(
	string SteamId64,
	string DemoPlayerName,
	int Kills,
	int Deaths,
	int Assists,
	int Headshots,
	int DamageDealt,
	int EntryKills,
	int EntryDeaths,
	int KastRounds,
	int UtilityDamage,
	int FlashAssists,
	int MultiKill2K,
	int MultiKill3K,
	int MultiKill4K,
	int MultiKill5K,
	IReadOnlyList<DeathPositionDto> DeathPositions);

/// <summary>What analysing an uploaded demo could tell the coach before they commit to logging the result — the map,
/// both possible team splits with their would-be score, which split (if any) the current roster's SteamID64s suggest
/// is "ours", every parsed player's raw totals for the eventual stat import, and the key of the full match timeline
/// parked in object storage until <c>AddResultCommand</c> claims it (null when storage isn't configured or saving failed),
/// plus the FACEIT prefill when the file name identified a FACEIT match (or a subtle note on why it couldn't be loaded).
/// <paramref name="TimelineNote"/> says why there will be no round timeline; <paramref name="IsIncomplete"/> marks a
/// recording that stops before the end of the match; <paramref name="DuplicateOf"/> is a logged match of the same game.</summary>
public record AnalyzeDemoResultDto(
	int RoundsPlayed,
	string? MapName,
	DemoTeamPreviewDto TeamA,
	DemoTeamPreviewDto TeamB,
	string? SuggestedTeam,
	IReadOnlyList<AnalyzedDemoPlayerDto> Players,
	string? PendingTimelineKey = null,
	FaceitMatchPrefillDto? FaceitMatch = null,
	string? FaceitNote = null,
	string? TimelineNote = null,
	bool IsIncomplete = false,
	DuplicateMatchDto? DuplicateOf = null);
