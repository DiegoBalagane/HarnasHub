using FluentValidation;
using HarnasHub.Application.Common;

namespace HarnasHub.Application.Features.AnalysisBoards.UpdateBoard;

/// <summary>Validation rules for <see cref="UpdateBoardCommand"/>.</summary>
public class UpdateBoardCommandValidator : AbstractValidator<UpdateBoardCommand>
{
	#region Private Fields

	private const int MaxStrokesLength = 2_000_000;

	#endregion

	#region Constructors

	public UpdateBoardCommandValidator()
	{
		RuleFor(x => x.Title)
			.NotEmpty().WithMessage("Tytuł tablicy jest wymagany.")
			.MaximumLength(150).WithMessage("Tytuł może mieć maksymalnie 150 znaków.");

		RuleFor(x => x.BackgroundImageObjectKey)
			.Must(key => key is null || StorageKeys.IsBoardImage(key)).WithMessage("Nieprawidłowy identyfikator tła tablicy.");

		RuleFor(x => x.StrokesJson)
			.NotEmpty().WithMessage("Brak danych rysunku.")
			.MaximumLength(MaxStrokesLength).WithMessage("Rysunek na tablicy jest zbyt duży.");
	}

	#endregion
}
