#region Usings

using HarnasHub.Application.Features.Nades.GetNadeSkills;
using HarnasHub.Application.Features.Nades.SetNadeSkill;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades;

public class NadeSkillTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly Guid _nade = Guid.NewGuid();
	private readonly Guid _user = Guid.NewGuid();

	#endregion

	#region Constructors

	public NadeSkillTests()
	{
		_db.Users.Add(new User { Id = _user, DiscordId = "1", DisplayName = "Zed", InGameNickname = "zz", AccessLevel = AccessLevel.Player });
		_db.NadeEntries.Add(new NadeEntry { Id = _nade, Title = "Smoke" });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_level_is_set_changed_and_cleared()
	{
		var levels = Enum.GetValues<NadeSkillLevel>();

		await Set(levels[0]);
		await Set(levels[^1]);
		Assert.Equal(levels[^1], Assert.Single(_db.NadeSkills).Level);

		await Set(null);
		Assert.Empty(_db.NadeSkills);
	}

	[Fact]
	public async Task An_unknown_grenade_is_rejected()
	{
		var result = await Handler().Handle(new SetNadeSkillCommand(Guid.NewGuid(), null), CancellationToken.None);

		Assert.True(result.IsError);
		Assert.Empty(_db.NadeSkills);
	}

	[Fact]
	public async Task The_list_names_squad_members_only()
	{
		var guest = Guid.NewGuid();
		_db.Users.Add(new User { Id = guest, DiscordId = "2", DisplayName = "Guest", AccessLevel = AccessLevel.Guest });
		_db.NadeSkills.Add(new NadeSkill { Id = Guid.NewGuid(), NadeEntryId = _nade, UserId = guest });
		await _db.SaveChangesAsync();
		await Set(Enum.GetValues<NadeSkillLevel>()[0]);

		var result = await new GetNadeSkillsHandler(_db).Handle(new GetNadeSkillsQuery(), CancellationToken.None);

		Assert.Equal("zz", Assert.Single(result.Value).Name);
	}

	[Fact]
	public void Validator_rejects_an_unknown_level() =>
		Assert.False(new SetNadeSkillCommandValidator().Validate(new SetNadeSkillCommand(_nade, (NadeSkillLevel)99)).IsValid);

	#endregion

	#region Private Methods

	private SetNadeSkillHandler Handler() => new(_db, new TestCurrentUserService(_user), new TestRealtimeNotifier());

	private async Task Set(NadeSkillLevel? level) =>
		Assert.False((await Handler().Handle(new SetNadeSkillCommand(_nade, level), CancellationToken.None)).IsError);

	#endregion
}
