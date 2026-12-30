#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Core.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.BestPlays.GenerateBestPlays;

/// <summary>Handles <see cref="GenerateBestPlaysCommand"/>: loads the pro demos, then lets the pure finders decide.</summary>
public class GenerateBestPlaysHandler(
	IApplicationDbContext dbContext,
	IFileStorage fileStorage,
	IJobProgress progress,
	ILogger<GenerateBestPlaysHandler> logger)
	: IRequestHandler<GenerateBestPlaysCommand, ErrorOr<BestPlaysDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<BestPlaysDto>> Handle(GenerateBestPlaysCommand request, CancellationToken cancellationToken)
	{
		if (!fileStorage.IsConfigured)
		{
			return BestPlaysErrors.StorageNotConfigured();
		}

		try
		{
			return await GenerateAsync(request, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Nie udało się wygenerować zagrań dla mapy {Map}", request.MapName);
			return BestPlaysErrors.GenerationFailed();
		}
	}

	#endregion

	#region Private Methods

	private async Task<BestPlaysDto> GenerateAsync(GenerateBestPlaysCommand request, CancellationToken cancellationToken)
	{
		var model = await ActiveRoundModel.LoadAsync(dbContext, cancellationToken);
		var data = await BestPlaysLoader.LoadAsync(
			dbContext, fileStorage, logger, request.MapName, request.Side, request.RoundKind, model is null,
			fraction => progress.Report(5 + (int)(fraction * 65), "Czytanie demek"), cancellationToken);
		IRoundChance chance = model is null ? new TableChance(data.Table) : new ModelChance(model.Model);

		progress.Report(70, "Liczenie granatów");
		var layout = SiteLocator.Locate(request.MapName, data.Plants, data.Rounds);
		var nades = NadeRanker.Rank(data.Rounds, layout, chance, request.Side, request.NadeCount, request.RoundKind);
		cancellationToken.ThrowIfCancellationRequested();
		nades = await MarkExistingAsync(nades, request, cancellationToken);

		progress.Report(80, "Układanie taktyk");
		var tactics = TacticFinder.Find(data.Rounds, layout, chance, request.Side, request.TacticCount, request.RoundKind);
		var kindRounds = data.Rounds.Count(r => r.Play is not null);

		return new BestPlaysDto(
			request.MapName,
			request.Side,
			chance.Source,
			model?.Number,
			data.Matches,
			data.Skipped,
			data.Rounds.Select(r => r.SeriesKey).Distinct().Count(),
			data.Rounds.Count,
			nades,
			tactics,
			nades.Count < request.NadeCount
				? PlayTexts.NadesShortage(data.Matches, nades.Count, request.NadeCount, request.RoundKind, data.Rounds.Count)
				: null,
			tactics.Count < request.TacticCount
				? PlayTexts.TacticsShortage(
					data.Matches, tactics.Count, request.TacticCount, request.RoundKind, kindRounds,
					data.Rounds.Count(r => PhaseDetector.Detect(r, layout).Phases is not null))
				: null)
		{
			RoundKind = request.RoundKind
		};
	}

	private async Task<List<BestNadeDto>> MarkExistingAsync(
		List<BestNadeDto> nades, GenerateBestPlaysCommand request, CancellationToken cancellationToken)
	{
		List<NadeEntry> library = await dbContext.NadeEntries.AsNoTracking()
			.Where(n => n.MapName == request.MapName && n.LandingX != null && n.LandingY != null)
			.ToListAsync(cancellationToken);

		return nades
			.Select(n => n with
			{
				ExistingNadeId = DemoNadeFormatter.FindDuplicate(library, request.MapName, n.Type, request.Side, n.LandX, n.LandY)?.Id
			})
			.ToList();
	}

	#endregion
}
