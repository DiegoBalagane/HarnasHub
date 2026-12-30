#region Usings

using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Application.Features.Tactics.DeleteTactic;
using HarnasHub.Application.Features.Tactics.UpdateTactic;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.ReadReceipts;

/// <summary>Removing or changing a record takes the data added to it along.</summary>
public class RemovalCascadeTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_removed_event_takes_its_agenda_and_plan_receipts()
	{
		var item = new Event { Id = Guid.NewGuid(), Title = "T" };
		_db.Events.Add(item);
		_db.TrainingAgendaItems.Add(new TrainingAgendaItem { Id = Guid.NewGuid(), EventId = item.Id, Title = "a" });
		AddReceipt(ReadReceiptKind.GamePlan, item.Id);
		await _db.SaveChangesAsync();

		await EventRemoval.StageAsync(_db, [item], CancellationToken.None);
		await _db.SaveChangesAsync();

		Assert.Empty(_db.TrainingAgendaItems);
		Assert.Empty(_db.ReadReceipts);
	}

	[Fact]
	public async Task A_removed_result_takes_its_round_comments()
	{
		var result = new MatchResult { Id = Guid.NewGuid(), Opponent = "X" };
		_db.MatchResults.Add(result);
		_db.RoundComments.Add(new RoundComment { Id = Guid.NewGuid(), MatchResultId = result.Id, Text = "a" });
		await _db.SaveChangesAsync();

		await ResultRemoval.StageAsync(_db, [result], CancellationToken.None);
		await _db.SaveChangesAsync();

		Assert.Empty(_db.RoundComments);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task A_changed_or_deleted_tactic_has_to_be_read_again(bool delete)
	{
		var tactic = new Tactic { Id = Guid.NewGuid(), Name = "B" };
		_db.Tactics.Add(tactic);
		AddReceipt(ReadReceiptKind.Tactic, tactic.Id);
		await _db.SaveChangesAsync();

		var failed = delete
			? (await new DeleteTacticHandler(_db, new TestRealtimeNotifier())
				.Handle(new DeleteTacticCommand(tactic.Id), CancellationToken.None)).IsError
			: (await new UpdateTacticHandler(_db, new TestCurrentUserService(Guid.NewGuid()), new TestRealtimeNotifier())
				.Handle(new UpdateTacticCommand(tactic.Id, "B2", default, null, [], []), CancellationToken.None)).IsError;

		Assert.False(failed);
		Assert.Empty(_db.ReadReceipts);
	}

	#endregion

	#region Private Methods

	private void AddReceipt(ReadReceiptKind kind, Guid target) =>
		_db.ReadReceipts.Add(new ReadReceipt { Id = Guid.NewGuid(), Kind = kind, TargetId = target });

	#endregion
}
