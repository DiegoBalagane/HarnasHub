#region Usings

using FluentValidation;
using HarnasHub.Application.Common;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Field rules shared by adding and editing a nade entry.</summary>
public static class NadeRules
{
	#region Public Methods

	/// <summary>Title of a lineup: required, up to 100 characters.</summary>
	public static void NadeTitle<T>(this IRuleBuilderInitial<T, string> rule) => rule
		.NotEmpty().WithMessage("Tytuł pozycji jest wymagany.")
		.MaximumLength(100).WithMessage("Tytuł może mieć maksymalnie 100 znaków.");

	/// <summary>Optional http(s) video link, up to 500 characters.</summary>
	public static void NadeVideoLink<T>(this IRuleBuilderInitial<T, string?> rule) => rule
		.Must(url => string.IsNullOrWhiteSpace(url) || LinkRules.IsWebLink(url))
		.WithMessage("Link do wideo musi być poprawnym adresem URL (http lub https).")
		.MaximumLength(500).WithMessage("Link może mieć maksymalnie 500 znaków.");

	#endregion
}
