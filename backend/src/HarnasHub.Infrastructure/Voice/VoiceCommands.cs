#region Usings

using HarnasHub.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetCord.Rest;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>The two Discord commands. Who may use them is checked here, on every use.</summary>
internal sealed class VoiceCommands(IVoiceRecorder recorder, VoiceRoster roster, IServiceScopeFactory scopeFactory)
{
	#region Public Fields

	/// <summary>Starts a recording on the channel of whoever typed it.</summary>
	public const string Start = "startharnas";

	/// <summary>Ends the running recording.</summary>
	public const string Stop = "stopharnas";

	#endregion

	#region Public Properties

	/// <summary>Commands to register on the team's server.</summary>
	public static IReadOnlyList<SlashCommandProperties> Definitions =>
	[
		new(Start, "Nagrywaj rozmowę na kanale głosowym, na którym jesteś"),
		new(Stop, "Zakończ nagrywanie rozmowy")
	];

	#endregion

	#region Public Methods

	/// <summary>Carries out <paramref name="command"/> and returns the answer for the person who typed it.</summary>
	public async Task<string> HandleAsync(string command, string discordId, CancellationToken cancellationToken)
	{
		await using var scope = scopeFactory.CreateAsyncScope();
		var user = await scope.ServiceProvider.GetRequiredService<IApplicationDbContext>().Users.AsNoTracking()
			.FirstOrDefaultAsync(u => u.DiscordId == discordId, cancellationToken);
		if (user is null || !RecordingRules.MayCommand(user))
		{
			return "Tę komendę mogą wpisać tylko członkowie drużyny.";
		}

		return command switch
		{
			Start => await StartAsync(discordId, user.Id, cancellationToken),
			Stop => await StopAsync(cancellationToken),
			_ => "Nie znam tej komendy."
		};
	}

	#endregion

	#region Private Methods

	private async Task<string> StartAsync(string discordId, Guid userId, CancellationToken cancellationToken)
	{
		if (roster.ChannelOf(discordId) is not { } channelId)
		{
			return "Wejdź najpierw na kanał głosowy.";
		}

		var started = await recorder.StartAsync(channelId, userId, cancellationToken);
		return started.IsError ? started.FirstError.Description : $"Nagrywam. Koniec: `/{Stop}`.";
	}

	private async Task<string> StopAsync(CancellationToken cancellationToken)
	{
		var stopped = await recorder.StopAsync(cancellationToken);
		return stopped.IsError ? stopped.FirstError.Description : "Nagranie zakończone. Za chwilę znajdziesz je w aplikacji.";
	}

	#endregion
}
