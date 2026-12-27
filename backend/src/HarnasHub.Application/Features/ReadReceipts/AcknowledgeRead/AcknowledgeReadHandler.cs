#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.ReadReceipts.AcknowledgeRead;

/// <summary>Handles <see cref="AcknowledgeReadCommand"/>.</summary>
public class AcknowledgeReadHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<AcknowledgeReadCommand, ErrorOr<Success>>
{
	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(AcknowledgeReadCommand request, CancellationToken cancellationToken)
	{
		var exists = request.Kind == ReadReceiptKind.GamePlan
			? await dbContext.EventGamePlans.AnyAsync(p => p.EventId == request.TargetId, cancellationToken)
			: await dbContext.Tactics.AnyAsync(t => t.Id == request.TargetId, cancellationToken);
		if (!exists)
		{
			return Error.NotFound("ReadReceipts.TargetNotFound", "Tego już nie ma — odśwież stronę.");
		}

		var alreadyRead = await dbContext.ReadReceipts.AnyAsync(
			r => r.Kind == request.Kind && r.TargetId == request.TargetId && r.UserId == currentUser.UserId,
			cancellationToken);
		if (!alreadyRead)
		{
			dbContext.ReadReceipts.Add(new ReadReceipt
			{
				Id = Guid.NewGuid(),
				Kind = request.Kind,
				TargetId = request.TargetId,
				UserId = currentUser.UserId,
				ReadAtUtc = DateTime.UtcNow
			});
			await dbContext.SaveChangesAsync(cancellationToken);
			await realtimeNotifier.NotifyAsync("read-receipts", cancellationToken);
		}

		return Result.Success;
	}

	#endregion
}
