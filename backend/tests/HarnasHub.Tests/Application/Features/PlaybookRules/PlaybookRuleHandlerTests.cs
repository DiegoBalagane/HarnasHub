using HarnasHub.Application.Features.PlaybookRules.GetPlaybookRules;
using HarnasHub.Application.Features.PlaybookRules.SetPlaybookRule;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HarnasHub.Tests.Application.Features.PlaybookRules;

public class PlaybookRuleHandlerTests
{
	#region Public Methods

	[Fact]
	public async Task Should_keep_one_rule_per_topic_and_map_and_notify()
	{
		await using var db = TestApplicationDbContext.Create();
		var userId = Guid.NewGuid();
		var notifier = new TestRealtimeNotifier();
		var handler = new SetPlaybookRuleHandler(db, new TestCurrentUserService(userId), notifier);

		await handler.Handle(new SetPlaybookRuleCommand(null, PlaybookRuleTopic.Economy, "Force po wygranej pistolówce."), CancellationToken.None);
		var result = await handler.Handle(new SetPlaybookRuleCommand(null, PlaybookRuleTopic.Economy, "  Zostawiamy 2000.  "), CancellationToken.None);

		Assert.False(result.IsError);
		var stored = await db.PlaybookRules.SingleAsync();
		Assert.Null(stored.MapName);
		Assert.Equal("Zostawiamy 2000.", stored.Text);
		Assert.Equal(userId, stored.UpdatedByUserId);
		Assert.Contains("playbook-rules", notifier.Topics);
	}

	[Fact]
	public async Task Should_return_the_general_rules_and_those_of_the_map()
	{
		await using var db = TestApplicationDbContext.Create();
		var set = new SetPlaybookRuleHandler(db, new TestCurrentUserService(Guid.NewGuid()), new TestRealtimeNotifier());
		await set.Handle(new SetPlaybookRuleCommand(MapName.Mirage, PlaybookRuleTopic.Economy, "Mirage"), CancellationToken.None);
		await set.Handle(new SetPlaybookRuleCommand(null, PlaybookRuleTopic.Economy, "Ogólna"), CancellationToken.None);
		await set.Handle(new SetPlaybookRuleCommand(MapName.Nuke, PlaybookRuleTopic.Economy, "Nuke"), CancellationToken.None);
		var get = new GetPlaybookRulesHandler(db);

		var mirage = await get.Handle(new GetPlaybookRulesQuery(MapName.Mirage), CancellationToken.None);
		var general = await get.Handle(new GetPlaybookRulesQuery(null), CancellationToken.None);

		Assert.Equal([(null, "Ogólna"), ("Mirage", "Mirage")], mirage.Value.Select(r => (r.MapName, r.Text)));
		Assert.Equal("Ogólna", Assert.Single(general.Value).Text);
	}

	[Fact]
	public async Task An_empty_text_removes_only_the_rule_of_that_map()
	{
		await using var db = TestApplicationDbContext.Create();
		var handler = new SetPlaybookRuleHandler(db, new TestCurrentUserService(Guid.NewGuid()), new TestRealtimeNotifier());
		await handler.Handle(new SetPlaybookRuleCommand(null, PlaybookRuleTopic.Comms, "Ogólna"), CancellationToken.None);
		await handler.Handle(new SetPlaybookRuleCommand(MapName.Mirage, PlaybookRuleTopic.Comms, "Mirage"), CancellationToken.None);

		var result = await handler.Handle(new SetPlaybookRuleCommand(MapName.Mirage, PlaybookRuleTopic.Comms, "  "), CancellationToken.None);

		Assert.False(result.IsError);
		Assert.Equal("Ogólna", (await db.PlaybookRules.SingleAsync()).Text);
	}

	[Fact]
	public void Should_refuse_a_text_over_the_limit()
	{
		var validator = new SetPlaybookRuleCommandValidator();

		var result = validator.Validate(new SetPlaybookRuleCommand(null, PlaybookRuleTopic.Comms, new string('a', 1001)));

		Assert.False(result.IsValid);
	}

	#endregion
}
