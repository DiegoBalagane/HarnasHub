using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Faceit;
using HarnasHub.Application.Features.OpponentReport.Shared;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Results.GetFaceitMatchPrefill;

/// <summary>Handles <see cref="GetFaceitMatchPrefillQuery"/> without re-parsing the demo.</summary>
public class GetFaceitMatchPrefillHandler(IFaceitClient faceitClient, FaceitDemoMatchLookup faceitLookup)
	: IRequestHandler<GetFaceitMatchPrefillQuery, ErrorOr<FaceitMatchPrefillDto>>
{
	#region Public Methods

	public async Task<ErrorOr<FaceitMatchPrefillDto>> Handle(GetFaceitMatchPrefillQuery request, CancellationToken cancellationToken)
	{
		if (!faceitClient.IsConfigured)
		{
			return OpponentReportErrors.FaceitNotConfigured;
		}

		if (FaceitLinkParser.Parse(request.MatchLink) is not { Kind: FaceitLinkKind.Match, Id: { } matchId })
		{
			return OpponentReportErrors.InvalidSource;
		}

		var found = await faceitLookup.FindAsync(new FaceitDemoFileReference(matchId, null), cancellationToken);
		return found.Match is { } match
			? FaceitMatchPrefillBuilder.Build(match, ToIds(request.TeamASteamIds), ToIds(request.TeamBSteamIds))
			: OpponentReportErrors.MatchNotFound;
	}

	#endregion

	#region Private Methods

	/// <summary>The SteamID64s that parse as numbers.</summary>
	private static List<long> ToIds(IReadOnlyList<string> steamIds) =>
		steamIds.Select(id => long.TryParse(id, out var parsed) ? parsed : 0).Where(id => id != 0).ToList();

	#endregion
}
