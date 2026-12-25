#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.DeactivateModel;

/// <summary>Handles <see cref="DeactivateModelCommand"/>.</summary>
public class DeactivateModelHandler(IApplicationDbContext dbContext) : IRequestHandler<DeactivateModelCommand, ErrorOr<Success>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<Success>> Handle(DeactivateModelCommand request, CancellationToken cancellationToken)
	{
		var active = await dbContext.RoundModelVersions.Where(v => v.IsActive).ToListAsync(cancellationToken);
		active.ForEach(v => v.IsActive = false);
		await dbContext.SaveChangesAsync(cancellationToken);

		return Result.Success;
	}

	#endregion
}
