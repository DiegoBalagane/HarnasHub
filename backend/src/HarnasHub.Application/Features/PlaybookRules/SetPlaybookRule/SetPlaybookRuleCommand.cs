using ErrorOr;
using HarnasHub.Core.Enums;
using MediatR;

namespace HarnasHub.Application.Features.PlaybookRules.SetPlaybookRule;

/// <summary>Writes the rule of a topic for one map, or for every map when <paramref name="MapName"/> is null; an empty
/// text removes it. Coach/Manager only — enforced at the endpoint.</summary>
public record SetPlaybookRuleCommand(MapName? MapName, PlaybookRuleTopic Topic, string? Text) : IRequest<ErrorOr<Success>>;
