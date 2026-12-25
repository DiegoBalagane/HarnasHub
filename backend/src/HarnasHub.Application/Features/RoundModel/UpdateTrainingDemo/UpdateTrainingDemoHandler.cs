#region Usings

using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.RoundModel.UpdateTrainingDemo;

/// <summary>Handles <see cref="UpdateTrainingDemoCommand"/>.</summary>
public class UpdateTrainingDemoHandler(IApplicationDbContext dbContext)
	: IRequestHandler<UpdateTrainingDemoCommand, ErrorOr<TrainingDemoDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<TrainingDemoDto>> Handle(UpdateTrainingDemoCommand request, CancellationToken cancellationToken)
	{
		var demo = await dbContext.TrainingDemos.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);
		if (demo is null)
		{
			return RoundModelErrors.DemoNotFound();
		}

		demo.PlayedAtUtc = request.PlayedAtUtc;
		demo.Source = request.Source.Trim();
		await dbContext.SaveChangesAsync(cancellationToken);

		return TrainingDemoDto.From(demo);
	}

	#endregion
}
