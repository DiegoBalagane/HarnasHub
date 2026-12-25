using ErrorOr;
using MediatR;

namespace HarnasHub.Application.Features.OpponentReport.PreviewFaceitLink;

/// <summary>Suggests an opponent name for a pasted FACEIT team or room link, without linking anything.</summary>
public record PreviewFaceitLinkQuery(string Source) : IRequest<ErrorOr<FaceitLinkPreviewDto>>;

/// <summary>One name for a team link or a room we played in; two for an undecided room; none for a nickname list.</summary>
public record FaceitLinkPreviewDto(IReadOnlyList<string> Names);
