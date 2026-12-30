#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Replay;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GetProRoundReplay;

/// <summary>Handles <see cref="GetProRoundReplayQuery"/>. Pro timelines carry no names, so the players are called by their
/// side: "T 1" to "CT 5".</summary>
public class GetProRoundReplayHandler(
	IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetProRoundReplayHandler> logger)
	: IRequestHandler<GetProRoundReplayQuery, ErrorOr<RoundReplayDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<RoundReplayDto>> Handle(GetProRoundReplayQuery request, CancellationToken cancellationToken)
	{
		var objectKey = await dbContext.TrainingDemos.AsNoTracking()
			.Where(d => d.Id == request.DemoId)
			.Select(d => d.TimelineObjectKey)
			.FirstOrDefaultAsync(cancellationToken);
		if (objectKey is null)
		{
			return BestPlaysErrors.DemoNotFound();
		}

		if (!fileStorage.IsConfigured)
		{
			return BestPlaysErrors.StorageNotConfigured();
		}

		DemoTimeline timeline;
		try
		{
			timeline = (await MatchTimelineStorage.LoadAsync(fileStorage, objectKey, cancellationToken)).Timeline;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogWarning(ex, "Nie udało się wczytać osi czasu demki pro {DemoId} (ObjectKey={ObjectKey})", request.DemoId, objectKey);
			return MatchAnalysisErrors.TimelineUnavailable;
		}

		if (timeline.Rounds.FirstOrDefault(r => r.Number == request.RoundNumber) is not { } round)
		{
			return MatchAnalysisErrors.RoundNotFound;
		}

		var ours = request.Side == MapSide.T ? round.TerroristSteamIds : round.CounterTerroristSteamIds;
		var replay = RoundReplayMapper.Build(timeline, request.RoundNumber, new ReplayPerspective(ours, [], null));
		return replay is null ? MatchAnalysisErrors.RoundNotFound : replay with { Players = Named(replay.Players) };
	}

	#endregion

	#region Private Methods

	private static List<ReplayPlayerDto> Named(IReadOnlyList<ReplayPlayerDto> players)
	{
		var numbers = new Dictionary<MapSide, int>();
		return players
			.Select(p =>
			{
				numbers[p.Side] = numbers.GetValueOrDefault(p.Side) + 1;
				return p with { Name = $"{p.Side} {numbers[p.Side]}" };
			})
			.ToList();
	}

	#endregion
}
