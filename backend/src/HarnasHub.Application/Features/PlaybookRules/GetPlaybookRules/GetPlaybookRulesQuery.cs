using ErrorOr;
using HarnasHub.Application.Features.PlaybookRules.Shared;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.PlaybookRules.GetPlaybookRules;

/// <summary>Returns the general rules together with those of <paramref name="MapName"/>; the client picks which one of
/// a topic applies. Without a map only the general rules come back.</summary>
public record GetPlaybookRulesQuery(MapName? MapName) : IRequest<ErrorOr<List<PlaybookRuleDto>>>;
