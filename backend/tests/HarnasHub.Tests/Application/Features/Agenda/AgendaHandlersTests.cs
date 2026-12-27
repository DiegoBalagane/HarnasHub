#region Usings

using HarnasHub.Application.Features.Agenda.GetEventAgenda;
using HarnasHub.Application.Features.Agenda.SetAgendaItemDone;
using HarnasHub.Application.Features.Agenda.SetEventAgenda;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Agenda;

public class AgendaHandlersTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly Guid _event = Guid.NewGuid();

	#endregion

	#region Constructors

	public AgendaHandlersTests()
	{
		_db.Events.Add(new Event { Id = _event, Title = "Training" });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task Saving_replaces_the_list_and_keeps_only_the_fields_of_each_kind()
	{
		await Set(Text("old"));

		await Set(
			new AgendaItemInput(AgendaItemKind.Text, "  warmup ", Guid.NewGuid(), 3, false),
			new AgendaItemInput(AgendaItemKind.Round, "round", Guid.NewGuid(), 4, true));

		var list = (await new GetEventAgendaHandler(_db).Handle(new GetEventAgendaQuery(_event), CancellationToken.None)).Value;
		Assert.Equal(["warmup", "round"], list.Select(i => i.Title));
		Assert.Null(list[0].TargetId);
		Assert.Null(list[0].RoundNumber);
		Assert.Equal((4, true), (list[1].RoundNumber, list[1].IsDone));
	}

	[Fact]
	public async Task An_unknown_event_is_rejected()
	{
		var result = await new SetEventAgendaHandler(_db, new TestRealtimeNotifier())
			.Handle(new SetEventAgendaCommand(Guid.NewGuid(), [Text("x")]), CancellationToken.None);

		Assert.Equal("Agenda.EventNotFound", result.FirstError.Code);
	}

	[Fact]
	public async Task An_item_is_ticked_only_within_its_own_event()
	{
		await Set(Text("a"));
		var item = _db.TrainingAgendaItems.Single();
		var handler = new SetAgendaItemDoneHandler(_db, new TestRealtimeNotifier());

		var foreign = await handler.Handle(new SetAgendaItemDoneCommand(Guid.NewGuid(), item.Id, true), CancellationToken.None);
		var own = await handler.Handle(new SetAgendaItemDoneCommand(_event, item.Id, true), CancellationToken.None);

		Assert.Equal("Agenda.ItemNotFound", foreign.FirstError.Code);
		Assert.False(own.IsError);
		Assert.True(_db.TrainingAgendaItems.Single().IsDone);
	}

	[Theory]
	[InlineData(AgendaItemKind.Text, "ok", false, null, true)]
	[InlineData(AgendaItemKind.Text, "", false, null, false)]
	[InlineData(AgendaItemKind.Round, "r", true, 1, true)]
	[InlineData(AgendaItemKind.Round, "r", false, 1, false)]
	[InlineData(AgendaItemKind.Round, "r", true, null, false)]
	[InlineData(AgendaItemKind.Round, "r", true, 61, false)]
	public void Validator_checks_each_item(AgendaItemKind kind, string title, bool hasTarget, int? round, bool valid)
	{
		var item = new AgendaItemInput(kind, title, hasTarget ? Guid.NewGuid() : null, round, false);

		Assert.Equal(valid, new SetEventAgendaCommandValidator().Validate(new SetEventAgendaCommand(_event, [item])).IsValid);
	}

	[Fact]
	public void Validator_limits_the_number_of_items()
	{
		var items = Enumerable.Range(0, SetEventAgendaCommandValidator.MaxItems + 1).Select(i => Text($"{i}")).ToList();

		Assert.False(new SetEventAgendaCommandValidator().Validate(new SetEventAgendaCommand(_event, items)).IsValid);
	}

	#endregion

	#region Private Methods

	private static AgendaItemInput Text(string title) => new(AgendaItemKind.Text, title, null, null, false);

	private async Task Set(params AgendaItemInput[] items) =>
		Assert.False((await new SetEventAgendaHandler(_db, new TestRealtimeNotifier())
			.Handle(new SetEventAgendaCommand(_event, [.. items]), CancellationToken.None)).IsError);

	#endregion
}
