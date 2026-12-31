#region Usings

using HarnasHub.Application.Common.Notifications;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Texts the bot leaves on the recorded channel, so that everybody there knows about the recording.</summary>
internal static class RecordingNotice
{
	#region Public Methods

	/// <summary>Posted before the first packet is kept.</summary>
	public static string Started(string? opponent, int retentionDays)
	{
		var match = string.IsNullOrWhiteSpace(opponent) ? string.Empty : $" (mecz z _{DiscordMessage.Escape(opponent)}_)";
		var days = retentionDays == 1 ? "1 dniu" : $"{retentionDays} dniach";

		return $"🔴 **Nagrywam tę rozmowę**{match}. Koniec: `/stopharnas`. Nagrania słyszy tylko drużyna, znikają po {days}.";
	}

	/// <summary>Replaces the first text when the recording is over.</summary>
	public static string Ended(TimeSpan length) =>
		$"Nagranie zakończone ({(int)length.TotalHours}:{length.Minutes:D2}:{length.Seconds:D2}). Znajdziesz je w aplikacji.";

	#endregion
}
