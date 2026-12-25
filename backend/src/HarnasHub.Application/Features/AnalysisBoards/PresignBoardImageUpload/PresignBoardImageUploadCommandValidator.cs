using FluentValidation;
using HarnasHub.Application.Common;

namespace HarnasHub.Application.Features.AnalysisBoards.PresignBoardImageUpload;

/// <summary>Validates <see cref="PresignBoardImageUploadCommand"/>: the size is required (it gets signed into the URL) and capped.</summary>
public class PresignBoardImageUploadCommandValidator : AbstractValidator<PresignBoardImageUploadCommand>
{
	public PresignBoardImageUploadCommandValidator()
	{
		RuleFor(c => c.SizeBytes)
			.GreaterThan(0).WithMessage("Brak rozmiaru pliku. Odśwież aplikację i spróbuj ponownie.")
			.LessThanOrEqualTo(UploadLimits.MaxBoardImageBytes).WithMessage($"Plik jest za duży (limit {UploadLimits.MaxBoardImageBytes / 1024 / 1024} MB).");
	}
}
