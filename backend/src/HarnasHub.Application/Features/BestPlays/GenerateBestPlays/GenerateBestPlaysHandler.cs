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

/// <summary>Handles <see cref="GenerateBestPlaysCommand"/>: loads the demos, then lets the pure rankers decide.</summary>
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
			dbContext, fileStorage, logger, request.MapName, request.Side, request.Source, model is null,
			fraction => progress.Report(5 + (int)(fraction * 75), "Czytanie demek"), cancellationToken);
		IRoundChance chance = model is null ? new TableChance(data.Table) : new ModelChance(model.Model);

		progress.Report(80, "Liczenie granatów");
		var nades = NadeRanker.Rank(data.Rounds, chance, request.MapName, request.Side, request.Source, request.NadeCount);
		cancellationToken.ThrowIfCancellationRequested();
		nades = await MarkExistingAsync(nades, request, cancellationToken);

		progress.Report(90, "Liczenie taktyk");
		var tactics = TacticRanker.Rank(data.Rounds, chance, request.MapName, request.Side, request.Source, request.TacticCount);

		var pro = request.Source == PlaySource.Pro;
		return new BestPlaysDto(
			request.MapName,
			request.Side,
			request.Source,
			chance.Source,
			model?.Number,
			data.Matches,
			data.Skipped,
			data.Rounds.Select(r => r.SeriesKey).Distinct().Count(),
			data.Rounds.Count,
			nades,
			tactics,
			nades.Count < request.NadeCount
				? PlayTexts.Shortage(request.Source, data.Matches, nades.Count, request.NadeCount,
					pro ? BestPlaysRules.ProNadeRounds : BestPlaysRules.OwnNadeRounds, "rzutów")
				: null,
			tactics.Count < request.TacticCount
				? PlayTexts.Shortage(request.Source, data.Matches, tactics.Count, request.TacticCount,
					pro ? BestPlaysRules.ProTacticRounds : BestPlaysRules.OwnTacticRounds, "zestawów granatów")
				: null);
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
