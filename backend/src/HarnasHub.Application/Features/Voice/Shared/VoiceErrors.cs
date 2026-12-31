using ErrorOr;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Domain errors of voice recording; the bot sends the descriptions to Discord as they are.</summary>
public static class VoiceErrors
{
	public static Error NotAvailable(string reason) => Error.Failure("Voice.NotAvailable", reason);

	public static Error AlreadyRecording(string channelName) => Error.Conflict(
		"Voice.AlreadyRecording", $"Już nagrywam na kanale {channelName}.");

	public static Error NotRecording => Error.Conflict("Voice.NotRecording", "Nic teraz nie nagrywam.");

	public static Error ChannelNotFound => Error.NotFound("Voice.ChannelNotFound", "Nie znaleziono tego kanału głosowego.");

	public static Error NoChannelAccess => Error.Failure(
		"Voice.NoChannelAccess", "Nie mogę wejść na ten kanał. Dodaj mnie w uprawnieniach kanału.");

	public static Error NoVoiceConnection => Error.Failure(
		"Voice.NoVoiceConnection", "Bot nie może połączyć się z głosem. Spróbuj ponownie za chwilę.");

	public static Error BotOutdated => Error.Failure("Voice.BotOutdated", "Trzeba zaktualizować bota.");

	public static Error NoticeRejected => Error.Failure(
		"Voice.NoticeRejected", "Nie mogę pisać na tym kanale, więc nie nagrywam. Daj mi prawo do wysyłania wiadomości.");

	public static Error StorageFull => Error.Conflict(
		"Voice.StorageFull", "Brakuje miejsca na nagrania. Usuń stare nagrania w aplikacji.");

	public static Error SaveFailed => Error.Failure("Voice.SaveFailed", "Nie udało się zapisać nagrania. Spróbuj ponownie za chwilę.");

	public static Error RecordingNotFound => Error.NotFound("Voice.RecordingNotFound", "Nie znaleziono tego nagrania.");

	public static Error TrackNotFound => Error.NotFound("Voice.TrackNotFound", "Nie znaleziono tej ścieżki.");

	public static Error SpeakerNotFound => Error.NotFound("Voice.SpeakerNotFound", "Nie znaleziono tej osoby.");

	public static Error NotYourTrack => Error.Forbidden("Voice.NotYourTrack", "Możesz usunąć tylko swój głos.");

	public static Error UnknownPerson => Error.Validation("UserId", "Tej osoby nie ma w drużynie.");

	public static Error UnknownMatch => Error.Validation("LinkedMatchIds", "Nie znaleziono tego meczu.");

	public static Error StillRecording => Error.Conflict(
		"Voice.StillRecording", "Trwa nagranie z głosem tej osoby. Poczekaj, aż się skończy i zapisze.");

	public static Error DeletionBlocked => Error.Conflict(
		"Voice.DeletionBlocked", "Nie można teraz usunąć nagrań: usuwanie plików jest wstrzymane. Szczegóły są w panelu admina.");
}
