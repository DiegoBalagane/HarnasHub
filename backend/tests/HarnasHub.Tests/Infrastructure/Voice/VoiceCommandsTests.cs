using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Infrastructure.Voice;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.DependencyInjection;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class VoiceCommandsTests
{
	#region Private Fields

	private const string TeamOnly = "Tę komendę mogą wpisać tylko członkowie drużyny.";
	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestVoiceRecorder _recorder = new();
	private readonly VoiceRoster _roster = new();

	#endregion

	#region Public Methods

	[Theory]
	[InlineData(VoiceCommands.Start)]
	[InlineData(VoiceCommands.Stop)]
	public async Task Guests_and_strangers_are_refused(string command)
	{
		await AddUserAsync("1", AccessLevel.Guest);
		_roster.Move("1", "10");
		_roster.Move("2", "10");

		Assert.Equal(TeamOnly, await HandleAsync(command, "1"));
		Assert.Equal(TeamOnly, await HandleAsync(command, "2"));
		Assert.Empty(_recorder.Started);
		Assert.Equal(0, _recorder.Stopped);
	}

	[Theory]
	[InlineData(AccessLevel.Player)]
	[InlineData(AccessLevel.Manager)]
	public async Task A_member_starts_on_the_channel_they_are_on(AccessLevel accessLevel)
	{
		var userId = await AddUserAsync("1", accessLevel);
		_roster.Move("1", "10");

		Assert.StartsWith("Nagrywam.", await HandleAsync(VoiceCommands.Start, "1"));
		Assert.Equal([("10", userId)], _recorder.Started);
	}

	[Fact]
	public async Task Starting_needs_a_voice_channel()
	{
		await AddUserAsync("1", AccessLevel.Player);

		Assert.Equal("Wejdź najpierw na kanał głosowy.", await HandleAsync(VoiceCommands.Start, "1"));
		Assert.Empty(_recorder.Started);
	}

	[Fact]
	public async Task A_refusal_is_answered_with_its_reason()
	{
		await AddUserAsync("1", AccessLevel.Player);
		_roster.Move("1", "10");
		_recorder.StartResult = VoiceErrors.AlreadyRecording("Mecz");
		_recorder.StopResult = VoiceErrors.NotRecording;

		Assert.Equal("Już nagrywam na kanale Mecz.", await HandleAsync(VoiceCommands.Start, "1"));
		Assert.Equal("Nic teraz nie nagrywam.", await HandleAsync(VoiceCommands.Stop, "1"));
	}

	[Fact]
	public async Task A_member_stops_from_anywhere()
	{
		await AddUserAsync("1", AccessLevel.Player);

		Assert.StartsWith("Nagranie zakończone.", await HandleAsync(VoiceCommands.Stop, "1"));
		Assert.Equal(1, _recorder.Stopped);
	}

	#endregion

	#region Private Methods

	private Task<string> HandleAsync(string command, string discordId)
	{
		var scopes = new ServiceCollection().AddScoped<IApplicationDbContext>(_ => _db.CreateSibling()).BuildServiceProvider()
			.GetRequiredService<IServiceScopeFactory>();
		return new VoiceCommands(_recorder, _roster, scopes).HandleAsync(command, discordId, CancellationToken.None);
	}

	private async Task<Guid> AddUserAsync(string discordId, AccessLevel accessLevel)
	{
		var user = new User { Id = Guid.NewGuid(), DiscordId = discordId, DisplayName = "Zenek", AccessLevel = accessLevel };
		_db.Users.Add(user);
		await _db.SaveChangesAsync();

		return user.Id;
	}

	#endregion
}
