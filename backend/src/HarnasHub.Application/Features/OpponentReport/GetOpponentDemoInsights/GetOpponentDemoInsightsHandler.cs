#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Demos;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.OpponentNotes.Shared;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.OpponentReport.Tendencies;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.GetOpponentDemoInsights;

/// <summary>Handles <see cref="GetOpponentDemoInsightsQuery"/>: the single source of the demo numbers on every report tab.</summary>
public class GetOpponentDemoInsightsHandler(
	IApplicationDbContext dbContext, IFileStorage fileStorage, ILogger<GetOpponentDemoInsightsHandler> logger)
	: IRequestHandler<GetOpponentDemoInsightsQuery, ErrorOr<OpponentDemoInsightsDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<OpponentDemoInsightsDto>> Handle(GetOpponentDemoInsightsQuery request, CancellationToken cancellationToken)
	{
		var set = await OpponentDemoFactsSource.LoadAsync(
			dbContext, fileStorage, logger, OpponentNames.ToKey(request.Name), cancellationToken);

		var steamIds = set.Included.SelectMany(i => i.Facts!.Players).Select(p => p.SteamId64).Distinct().ToList();
		var names = await PlayerNameResolver.LoadKnownNamesAsync(dbContext, steamIds, cancellationToken);
		var included = set.Included
			.Select(i => i with
			{
				Facts = i.Facts! with
				{
					Players = i.Facts!.Players.Select(p => p with { Name = PlayerNameResolver.Choose(p.SteamId64, p.Name, names) }).ToList()
				}
			})
			.ToList();

		var maps = included
			.Where(i => i.Map is not null)
			.GroupBy(i => i.Map!.Value)
			.Select(g => OpponentTendencyAggregator.Aggregate(g.Key, g.Select(i => i.Facts!).ToList()))
			.OrderByDescending(m => m.Demos)
			.ThenBy(m => m.MapName, StringComparer.Ordinal)
			.ToList();
		var economy = EconomyTendencyAggregator.Aggregate(included.Select(i => i.Facts!).ToList());

		var ours = await MatchTimelineAttacher.LoadRosterSteamIdsAsync(dbContext, cancellationToken);
		var players = OpponentDemoPlayersBuilder.Build(included, ours, await LoadFaceitAsync(steamIds, cancellationToken));

		return new OpponentDemoInsightsDto(
			new OpponentDemoSummaryDto(
				fileStorage.IsConfigured, set.Matches, set.MatchesWithDemo, included.Count, included.Sum(i => i.Facts!.Rounds.Count)),
			set.Items
				.OrderByDescending(i => i.PlayedAtUtc ?? DateTime.MinValue)
				.Select(i => new OpponentDemoSourceDto(
					i.Kind.ToString(), i.SourceId, i.Map?.ToString(), i.PlayedAtUtc, i.RoundsCount, i.OurScore, i.OpponentScore, i.Status.ToString()))
				.ToList(),
			OpponentFindingBuilder.Build(maps, economy),
			maps,
			players);
	}

	#endregion

	#region Private Methods

	private async Task<Dictionary<long, FaceitPlayerDto>> LoadFaceitAsync(IReadOnlyCollection<long> steamIds, CancellationToken cancellationToken)
	{
		var wanted = steamIds.Select(id => id.ToString()).ToList();
		var rows = await dbContext.FaceitPlayers.AsNoTracking()
			.Where(p => p.SteamId64 != null && wanted.Contains(p.SteamId64))
			.OrderByDescending(p => p.UpdatedAtUtc)
			.ToListAsync(cancellationToken);

		var bySteamId = new Dictionary<long, FaceitPlayerDto>();
		foreach (var row in rows)
		{
			if (long.TryParse(row.SteamId64, out var id))
			{
				bySteamId.TryAdd(id, new FaceitPlayerDto(row.Id, row.Nickname, row.Elo, row.SkillLevel));
			}
		}

		return bySteamId;
	}

	#endregion
}
