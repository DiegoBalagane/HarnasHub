using HarnasHub.Core.Entities;

namespace HarnasHub.Application.Features.Agenda.Shared;

/// <summary>One agenda point; <paramref name="Kind"/> is the enum name.</summary>
public record AgendaItemDto(Guid Id, string Kind, string Title, Guid? TargetId, int? RoundNumber, bool IsDone)
{
	/// <summary>Maps a stored point.</summary>
	public static AgendaItemDto From(TrainingAgendaItem item) =>
		new(item.Id, item.Kind.ToString(), item.Title, item.TargetId, item.RoundNumber, item.IsDone);
}
