using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.PlaybookRules.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.PlaybookRules.GetPlaybookRules;

/// <summary>Handles <see cref="GetPlaybookRulesQuery"/>.</summary>
public class GetPlaybookRulesHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetPlaybookRulesQuery, ErrorOr<List<PlaybookRuleDto>>>
{
	#region Public Methods

	public async Task<ErrorOr<List<PlaybookRuleDto>>> Handle(GetPlaybookRulesQuery request, CancellationToken cancellationToken)
	{
		var rules = await dbContext.PlaybookRules.AsNoTracking()
			.Where(r => r.MapName == null || r.MapName == request.MapName)
			.ToListAsync(cancellationToken);

		return rules
			.OrderBy(r => r.Topic)
			.ThenBy(r => r.MapName.HasValue)
			.Select(r => new PlaybookRuleDto(r.Topic.ToString(), r.MapName?.ToString(), r.Text, r.UpdatedAtUtc))
			.ToList();
	}

	#endregion
}
