#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.Tactics.ImportTacticFromDemo;

/// <summary>Handles <see cref="ImportTacticFromDemoCommand"/>: lays the grenades out in steps by time, gives the throwers
/// the five slots in the order of their first throw and, when asked, links every throw to a nade library entry.</summary>
public class ImportTacticFromDemoHandler(IApplicationDbContext dbContext, ICurrentUserService currentUser, IRealtimeNotifier realtimeNotifier)
	: IRequestHandler<ImportTacticFromDemoCommand, ErrorOr<TacticDetailDto>>
{
	#region Constants

	/// <summary>A pause between throws longer than this starts a new step.</summary>
	private const float StepGapSeconds = 10f;

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<TacticDetailDto>> Handle(ImportTacticFromDemoCommand request, CancellationToken cancellationToken)
	{
		var tactic = new Tactic
		{
			Id = Guid.NewGuid(),
			MapName = request.MapName,
			Side = request.Side,
			Name = request.Name,
			Economy = request.Economy,
			Note = request.Note,
			CreatedByUserId = currentUser.UserId,
			CreatedAtUtc = DateTime.UtcNow
		};

		var grenades = request.Grenades.OrderBy(g => g.SecondsIntoRound).ToList();
		var throwers = grenades.Select(g => g.ThrowerName).Distinct().Take(TacticContentRules.PlayerCount).ToList();
		int? SlotOf(string thrower) => throwers.IndexOf(thrower) is var index && index >= 0 ? index + 1 : null;

		var players = TacticContentFactory.DefaultPlayers()
			.Select(p => p.Slot <= throwers.Count ? p with { Label = Cut(throwers[p.Slot - 1], TacticContentRules.MaxLabelLength) } : p)
			.Select(p => TacticContentFactory.ToPlayer(tactic.Id, p))
			.ToList();

		var linker = request.AddToNadeLibrary
			? await NadeLibraryLinker.LoadAsync(dbContext, request.MapName, request.Side, currentUser.UserId, cancellationToken)
			: null;

		var steps = SplitIntoSteps(grenades)
			.Select((group, index) => new TacticStepDto(
				TacticPhase.Other,
				(int)ClampSecond(group[0].SecondsIntoRound),
				$"Granaty od {DemoNadeFormatter.FormatTime(ClampSecond(group[0].SecondsIntoRound))}",
				null,
				null,
				null,
				// The import knows nothing about a player's place beyond where the first grenade left their hand.
				group.Where(g => SlotOf(g.ThrowerName) is not null)
					.DistinctBy(g => g.ThrowerName)
					.Select(g => new TacticStepPositionDto(SlotOf(g.ThrowerName)!.Value, g.ThrowX, g.ThrowY, []))
					.ToList(),
				group.Select(g => new TacticThrowDto(
						SlotOf(g.ThrowerName),
						g.Type,
						g.ThrowX,
						g.ThrowY,
						g.LandX,
						g.LandY,
						ClampSecond(g.SecondsIntoRound),
						Given(g.Description) is { } purpose ? Cut(purpose, TacticContentRules.MaxPurposeLength) : null,
						linker?.LinkOrCreate(g.Type, g.ThrowX, g.ThrowY, g.LandX, g.LandY, g.Title, g.Description)))
					.ToList(),
				index == 0
					? (request.Positions ?? []).Select(p => new TacticPointDto(p.X, p.Y, p.Description)).ToList()
					: []))
			.ToList();

		dbContext.Tactics.Add(tactic);
		dbContext.TacticPlayers.AddRange(players);
		dbContext.TacticSteps.AddRange(TacticContentFactory.ToSteps(tactic.Id, steps));
		await dbContext.SaveChangesAsync(cancellationToken);

		await realtimeNotifier.NotifyAsync("tactics", cancellationToken);
		if (request.AddToNadeLibrary)
		{
			await realtimeNotifier.NotifyAsync("nades", cancellationToken);
		}

		return await TacticContentReader.ReadAsync(dbContext, tactic, currentUser.UserId, cancellationToken);
	}

	#endregion

	#region Private Methods

	/// <summary>Groups the throws, sorted by time: a new group after a pause or when a step is full.</summary>
	private static List<List<ImportedNadeInput>> SplitIntoSteps(List<ImportedNadeInput> grenades)
	{
		var groups = new List<List<ImportedNadeInput>>();

		foreach (var grenade in grenades)
		{
			var current = groups.Count > 0 ? groups[^1] : null;
			var startsNew = current is null
				|| (groups.Count < TacticContentRules.MaxSteps
					&& (current.Count >= TacticContentRules.MaxThrowsPerStep
						|| grenade.SecondsIntoRound - current[^1].SecondsIntoRound > StepGapSeconds));

			if (startsNew)
			{
				groups.Add([grenade]);
			}
			else
			{
				current!.Add(grenade);
			}
		}

		return groups;
	}

	private static float ClampSecond(float second) => Math.Clamp(second, 0f, TacticContentRules.MaxSecond);

	private static string Cut(string text, int length) => text.Length > length ? text[..length] : text;

	private static string? Given(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

	#endregion
}
