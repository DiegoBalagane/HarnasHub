#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared;

/// <summary>Read side shared by the timeline and insights queries: finds the match and its analysis row, loads the
/// stored timeline from object storage and maps it, resolving "us" from the stored team or (for older rows without
/// one) the roster and the recorded score.</summary>
public static class MatchTimelineLoader
{
	#region Public Methods

	/// <summary>Loads and maps the match's timeline, or a NotFound/Failure error.</summary>
	public static async Task<ErrorOr<MatchTimelineDto>> LoadAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Guid matchResultId,
		CancellationToken cancellationToken)
	{
		var loaded = await LoadRawAsync(dbContext, fileStorage, logger, matchResultId, cancellationToken);
		return loaded.IsError
			? loaded.Errors
			: MatchTimelineMapper.Map(loaded.Value.Stored, loaded.Value.OurTeam.ToList()) with { ExcludedPlayers = loaded.Value.Excluded };
	}

	/// <summary>Loads the stored timeline and resolves our team (stored, else roster/score), or a NotFound/Failure error.</summary>
	public static async Task<ErrorOr<LoadedMatchTimeline>> LoadRawAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		Guid matchResultId,
		CancellationToken cancellationToken)
	{
		var result = await dbContext.MatchResults.AsNoTracking().FirstOrDefaultAsync(r => r.Id == matchResultId, cancellationToken);
		if (result is null)
		{
			return ResultErrors.MatchNotFound;
		}

		var analysis = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.FirstOrDefaultAsync(a => a.MatchResultId == matchResultId, cancellationToken);
		if (analysis is null)
		{
			return MatchAnalysisErrors.TimelineNotFound;
		}

		if (!fileStorage.IsConfigured)
		{
			return ResultErrors.StorageNotConfigured;
		}

		var stored = await ReadAsync(fileStorage, logger, analysis, cancellationToken);
		if (stored.IsError)
		{
			return stored.Errors;
		}

		var timeline = await PlayerNameResolver.ApplyAsync(dbContext, stored.Value.Timeline, cancellationToken);
		return await CompleteAsync(
			stored.Value with { Timeline = timeline }, result, analysis,
			() => MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken));
	}

	/// <summary>Batch form of <see cref="LoadRawAsync"/> for several matches: the analyses, roster and player names are queried once.
	/// Matches whose timeline is missing or unreadable are left out of the result.</summary>
	public static async Task<Dictionary<Guid, LoadedMatchTimeline>> LoadManyRawAsync(
		IApplicationDbContext dbContext,
		IFileStorage fileStorage,
		ILogger logger,
		IReadOnlyCollection<MatchResult> results,
		CancellationToken cancellationToken)
	{
		var loaded = new Dictionary<Guid, LoadedMatchTimeline>();
		if (results.Count == 0 || !fileStorage.IsConfigured)
		{
			return loaded;
		}

		var ids = results.Select(r => r.Id).ToList();
		var analyses = await dbContext.MatchDemoAnalyses.AsNoTracking()
			.Where(a => ids.Contains(a.MatchResultId))
			.ToDictionaryAsync(a => a.MatchResultId, cancellationToken);
		var read = new List<(MatchResult Result, MatchDemoAnalysis Analysis, StoredDemoTimeline Stored)>();
		foreach (var result in results)
		{
			if (analyses.TryGetValue(result.Id, out var analysis)
				&& await ReadAsync(fileStorage, logger, analysis, cancellationToken) is { IsError: false } stored)
			{
				read.Add((result, analysis, stored.Value));
			}
		}

		var timelines = await PlayerNameResolver.ApplyManyAsync(dbContext, read.Select(r => r.Stored.Timeline).ToList(), cancellationToken);
		HashSet<long>? roster = null;
		for (var i = 0; i < read.Count; i++)
		{
			loaded[read[i].Result.Id] = await CompleteAsync(
				read[i].Stored with { Timeline = timelines[i] }, read[i].Result, read[i].Analysis,
				async () => roster ??= await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken))
				with
			{ DemoNames = TimelinePlayerNames.Collect(read[i].Stored.Timeline).Values.ToList() };
		}

		return loaded;
	}

	#endregion

	#region Private Methods

	/// <summary>Reads the stored timeline of an analysis, or a Failure error when the file can't be read.</summary>
	private static async Task<ErrorOr<StoredDemoTimeline>> ReadAsync(
		IFileStorage fileStorage, ILogger logger, MatchDemoAnalysis analysis, CancellationToken cancellationToken)
	{
		try
		{
			return await MatchTimelineStorage.LoadAsync(fileStorage, analysis.ObjectKey, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się wczytać osi czasu meczu {MatchResultId} (ObjectKey={ObjectKey})", analysis.MatchResultId, analysis.ObjectKey);
			return await IsGoneAsync(fileStorage, analysis.ObjectKey, cancellationToken)
				? MatchAnalysisErrors.TimelineFileMissing
				: MatchAnalysisErrors.TimelineUnavailable;
		}
	}

	// A store that cannot answer is not the same as a missing file.
	private static async Task<bool> IsGoneAsync(IFileStorage fileStorage, string objectKey, CancellationToken cancellationToken)
	{
		try
		{
			return !await fileStorage.ExistsAsync(objectKey, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return false;
		}
	}

	/// <summary>Applies the exclusions to a named timeline and resolves our team.</summary>
	private static async Task<LoadedMatchTimeline> CompleteAsync(
		StoredDemoTimeline stored, MatchResult result, MatchDemoAnalysis analysis, Func<Task<HashSet<long>>> loadRoster)
	{
		var names = TimelinePlayerNames.Collect(stored.Timeline);
		var excluded = analysis.ExcludedSteamIds
			.Select(id => new ExcludedPlayerDto(id.ToString(), names.TryGetValue(id, out var name) ? name : PlayerNameResolver.Fallback(id)))
			.ToList();
		stored = stored with { Timeline = RoundParticipants.Exclude(stored.Timeline, analysis.ExcludedSteamIds) };

		IReadOnlyList<long> ourTeam = analysis.OurTeamSteamIds;
		if (ourTeam.Count == 0)
		{
			var roster = await loadRoster();
			ourTeam = TimelineTeamResolver.ResolveOurTeam(stored.Timeline.Rounds, roster, result.OurScore, result.OpponentScore);
		}

		return new LoadedMatchTimeline(stored, ourTeam, excluded);
	}

	#endregion
}

/// <summary>A match's stored timeline plus the SteamID64s resolved as "us" (empty when unknown).</summary>
public record LoadedMatchTimeline(StoredDemoTimeline Stored, IReadOnlyList<long> OurTeam, IReadOnlyList<ExcludedPlayerDto>? ExcludedPlayers = null)
{
	/// <summary>The names the demo itself used (batch load only), for anonymising free text.</summary>
	public IReadOnlyList<string> DemoNames { get; init; } = [];

	/// <summary>The manually excluded players (never null).</summary>
	public IReadOnlyList<ExcludedPlayerDto> Excluded => ExcludedPlayers ?? [];
}
