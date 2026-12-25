using ErrorOr;
using HarnasHub.Application.Features.Results.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Results.GetFaceitMatchPrefill;

/// <summary>Result form prefill from a pasted FACEIT room link, for a demo whose file name no longer says which match it was.
/// The two SteamID64 lists are the analysed demo's round-1 teams ("A" and "B").</summary>
public record GetFaceitMatchPrefillQuery(string MatchLink, IReadOnlyList<string> TeamASteamIds, IReadOnlyList<string> TeamBSteamIds)
	: IRequest<ErrorOr<FaceitMatchPrefillDto>>;
