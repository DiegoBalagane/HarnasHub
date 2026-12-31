using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.PlaybookRules.SetPlaybookRule;

/// <summary>Handles <see cref="SetPlaybookRuleCommand"/> as an upsert keyed by map and topic.</summary>
public class SetPlaybookRuleHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<SetPlaybookRuleCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(SetPlaybookRuleCommand request, CancellationToken cancellationToken)
	{
		var rule = await dbContext.PlaybookRules
			.FirstOrDefaultAsync(r => r.MapName == request.MapName && r.Topic == request.Topic, cancellationToken);
		var text = request.Text?.Trim();

		if (string.IsNullOrEmpty(text))
		{
			if (rule is not null)
			{
				dbContext.PlaybookRules.Remove(rule);
			}
		}
		else
		{
			if (rule is null)
			{
				rule = new PlaybookRule { Id = Guid.NewGuid(), MapName = request.MapName, Topic = request.Topic };
				dbContext.PlaybookRules.Add(rule);
			}

			rule.Text = text;
			rule.UpdatedByUserId = currentUser.UserId;
			rule.UpdatedAtUtc = DateTime.UtcNow;
		}

		await dbContext.SaveChangesAsync(cancellationToken);
		await realtimeNotifier.NotifyAsync("playbook-rules", cancellationToken);

		return Result.Success;
	}

	#endregion
}
