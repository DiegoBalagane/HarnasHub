#region Usings

using HarnasHub.Application.Features.ReadReceipts.AcknowledgeRead;
using HarnasHub.Application.Features.ReadReceipts.GetReadReceipts;
using HarnasHub.Application.Features.ReadReceipts.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.ReadReceipts;

public class ReadReceiptHandlersTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly Guid _tactic = Guid.NewGuid();
	private readonly Guid _reader = Guid.NewGuid();

	#endregion

	#region Constructors

	public ReadReceiptHandlersTests()
	{
		_db.Tactics.Add(new Tactic { Id = _tactic, Name = "B" });
		_db.Users.Add(new User { Id = _reader, DiscordId = "1", DisplayName = "Ann", AccessLevel = AccessLevel.Player });
		_db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "2", DisplayName = "Bob", InGameNickname = "bobby", AccessLevel = AccessLevel.Player });
		_db.Users.Add(new User { Id = Guid.NewGuid(), DiscordId = "3", DisplayName = "Guest", AccessLevel = AccessLevel.Guest });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task Confirming_twice_stores_one_receipt_and_splits_the_squad()
	{
		await Acknowledge(ReadReceiptKind.Tactic, _tactic);
		await Acknowledge(ReadReceiptKind.Tactic, _tactic);

		var dto = (await new GetReadReceiptsHandler(_db, new TestCurrentUserService(_reader))
			.Handle(new GetReadReceiptsQuery(ReadReceiptKind.Tactic, _tactic), CancellationToken.None)).Value;

		Assert.Single(_db.ReadReceipts);
		Assert.True(dto.IsReadByMe);
		Assert.Equal(["Ann"], dto.Read);
		Assert.Equal(["bobby"], dto.Unread);
	}

	[Theory]
	[InlineData(ReadReceiptKind.Tactic)]
	[InlineData(ReadReceiptKind.GamePlan)]
	public async Task A_missing_target_cannot_be_confirmed(ReadReceiptKind kind)
	{
		var result = await new AcknowledgeReadHandler(_db, new TestCurrentUserService(_reader), new TestRealtimeNotifier())
			.Handle(new AcknowledgeReadCommand(kind, Guid.NewGuid()), CancellationToken.None);

		Assert.Equal("ReadReceipts.TargetNotFound", result.FirstError.Code);
	}

	[Fact]
	public async Task Removal_clears_only_receipts_of_the_given_kind_and_target()
	{
		var other = Guid.NewGuid();
		_db.ReadReceipts.Add(new ReadReceipt { Id = Guid.NewGuid(), Kind = ReadReceiptKind.Tactic, TargetId = _tactic });
		_db.ReadReceipts.Add(new ReadReceipt { Id = Guid.NewGuid(), Kind = ReadReceiptKind.GamePlan, TargetId = _tactic });
		_db.ReadReceipts.Add(new ReadReceipt { Id = Guid.NewGuid(), Kind = ReadReceiptKind.Tactic, TargetId = other });
		await _db.SaveChangesAsync();

		await ReadReceiptRemoval.StageAsync(_db, ReadReceiptKind.Tactic, [_tactic], CancellationToken.None);
		await _db.SaveChangesAsync();

		Assert.Equal(2, _db.ReadReceipts.Count());
		Assert.DoesNotContain(_db.ReadReceipts, r => r.Kind == ReadReceiptKind.Tactic && r.TargetId == _tactic);
	}

	#endregion

	#region Private Methods

	private async Task Acknowledge(ReadReceiptKind kind, Guid target) =>
		Assert.False((await new AcknowledgeReadHandler(_db, new TestCurrentUserService(_reader), new TestRealtimeNotifier())
			.Handle(new AcknowledgeReadCommand(kind, target), CancellationToken.None)).IsError);

	#endregion
}
