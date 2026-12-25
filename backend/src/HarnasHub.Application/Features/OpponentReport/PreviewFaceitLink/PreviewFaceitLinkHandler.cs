using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Faceit;
using HarnasHub.Application.Features.OpponentReport.Shared;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HarnasHub.Application.Features.OpponentReport.PreviewFaceitLink;

/// <summary>Handles <see cref="PreviewFaceitLinkQuery"/>.</summary>
public class PreviewFaceitLinkHandler(
	IFaceitClient faceitClient,
	FaceitDemoMatchLookup faceitLookup,
	ILogger<PreviewFaceitLinkHandler> logger)
	: IRequestHandler<PreviewFaceitLinkQuery, ErrorOr<FaceitLinkPreviewDto>>
{
	#region Public Methods

	public async Task<ErrorOr<FaceitLinkPreviewDto>> Handle(PreviewFaceitLinkQuery request, CancellationToken cancellationToken)
	{
		if (!faceitClient.IsConfigured)
		{
			return OpponentReportErrors.FaceitNotConfigured;
		}

		var source = FaceitLinkParser.Parse(request.Source);
		return source switch
		{
			null => OpponentReportErrors.InvalidSource,
			{ Kind: FaceitLinkKind.Team } => await FromTeamAsync(source.Id!, cancellationToken),
			{ Kind: FaceitLinkKind.Match } => await FromMatchAsync(source.Id!, cancellationToken),
			_ => new FaceitLinkPreviewDto([])
		};
	}

	#endregion

	#region Private Methods

	/// <summary>The FACEIT team's own name.</summary>
	private async Task<ErrorOr<FaceitLinkPreviewDto>> FromTeamAsync(string teamId, CancellationToken cancellationToken)
	{
		try
		{
			var team = await faceitClient.GetTeamAsync(teamId, cancellationToken);
			return team is null ? OpponentReportErrors.TeamNotFound : new FaceitLinkPreviewDto([team.Name]);
		}
		catch (HttpRequestException ex)
		{
			logger.LogWarning(ex, "Nie udało się pobrać drużyny FACEIT {TeamId}", teamId);
			return OpponentReportErrors.FaceitUnavailable;
		}
	}

	/// <summary>The faction that isn't ours, or both when we weren't in the room; already linked names win.</summary>
	private async Task<ErrorOr<FaceitLinkPreviewDto>> FromMatchAsync(string matchId, CancellationToken cancellationToken)
	{
		var found = await faceitLookup.FindAsync(new FaceitDemoFileReference(matchId, null), cancellationToken);
		if (found.Match is not { } match)
		{
			return OpponentReportErrors.MatchNotFound;
		}

		var names = match.Match.Factions
			.Select((faction, index) => (name: match.LinkedOpponentNames[index] ?? faction.Name, index))
			.Where(f => f.index != match.OurFactionIndex)
			.Select(f => f.name)
			.ToList();
		return new FaceitLinkPreviewDto(names);
	}

	#endregion
}
