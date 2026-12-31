#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

#endregion

namespace HarnasHub.Application.Features.RoundModel.ActivateModelVersion;

/// <summary>Handles <see cref="ActivateModelVersionCommand"/>: only a version that was fitted on pro demos alone, passed
/// every condition and uses today's features can be switched on.</summary>
public class ActivateModelVersionHandler(IApplicationDbContext dbContext, ILogger<ActivateModelVersionHandler> logger)
	: IRequestHandler<ActivateModelVersionCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(ActivateModelVersionCommand request, CancellationToken cancellationToken)
	{
		var version = await dbContext.RoundModelVersions.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken);
		if (version is null)
		{
			return RoundModelErrors.VersionNotFound();
		}

		if (version.OwnMatchCount > 0 && !version.IsActive)
		{
			return RoundModelErrors.LearnedFromOwnMatches();
		}

		if (!version.Passed || version.ModelJson is null)
		{
			return RoundModelErrors.VersionNotPassed();
		}

		var model = RoundWinModel.FromJson(version.ModelJson);
		if (model.IsError)
		{
			return model.Errors;
		}

		try
		{
			// Two saves: the old one is switched off first, so the one-active index is never broken in between.
			var others = await dbContext.RoundModelVersions
				.Where(v => v.IsActive && v.Id != version.Id)
				.ToListAsync(cancellationToken);
			others.ForEach(v => v.IsActive = false);
			await dbContext.SaveChangesAsync(cancellationToken);

			version.IsActive = true;
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex)
		{
			logger.LogWarning(ex, "Nie udało się włączyć wersji modelu {Number}", version.Number);
			return RoundModelErrors.ActivationConflict();
		}

		return Result.Success;
	}

	#endregion
}
