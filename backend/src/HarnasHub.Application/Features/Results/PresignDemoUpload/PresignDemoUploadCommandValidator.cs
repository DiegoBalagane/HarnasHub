using FluentValidation;
using HarnasHub.Application.Common;

namespace HarnasHub.Application.Features.Results.PresignDemoUpload;

/// <summary>Validates <see cref="PresignDemoUploadCommand"/>: the size is required (it gets signed into the URL) and capped.</summary>
public class PresignDemoUploadCommandValidator : AbstractValidator<PresignDemoUploadCommand>
{
	public PresignDemoUploadCommandValidator()
	{
		RuleFor(c => c.SizeBytes)
			.GreaterThan(0).WithMessage("Brak rozmiaru pliku. Odśwież aplikację i spróbuj ponownie.")
			.LessThanOrEqualTo(UploadLimits.MaxDemoBytes).WithMessage($"Plik jest za duży (limit {UploadLimits.MaxDemoBytes / 1024 / 1024} MB).");
	}
}
