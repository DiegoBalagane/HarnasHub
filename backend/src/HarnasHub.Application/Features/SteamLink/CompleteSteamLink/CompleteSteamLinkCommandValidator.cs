using System.Text.RegularExpressions;
using FluentValidation;

namespace HarnasHub.Application.Features.SteamLink.CompleteSteamLink;

/// <summary>Size limits of <see cref="CompleteSteamLinkCommand"/>; the meaning of the fields is checked by the handler.</summary>
public partial class CompleteSteamLinkCommandValidator : AbstractValidator<CompleteSteamLinkCommand>
{
	#region Public Fields

	/// <summary>Most fields a Steam response may carry.</summary>
	public const int MaxParameters = 30;

	/// <summary>Longest accepted field name.</summary>
	public const int MaxKeyLength = 64;

	/// <summary>Longest accepted field value.</summary>
	public const int MaxValueLength = 2048;

	#endregion

	#region Private Fields

	private const string InvalidMessage = "Odpowiedź ze Steam jest nieprawidłowa. Spróbuj ponownie.";

	#endregion

	#region Constructors

	public CompleteSteamLinkCommandValidator()
	{
		RuleFor(x => x.State).NotEmpty().MaximumLength(200).WithMessage(InvalidMessage);

		RuleFor(x => x.Parameters)
			.Cascade(CascadeMode.Stop)
			.NotNull().WithMessage(InvalidMessage)
			.Must(parameters => parameters.Count is > 0 and <= MaxParameters
				&& parameters.All(p => FieldName().IsMatch(p.Key)
					&& p.Key.Length <= MaxKeyLength
					&& p.Value is { Length: <= MaxValueLength }))
			.WithMessage(InvalidMessage);
	}

	#endregion

	#region Private Methods

	// Strict names, so no field Steam's parser could read as another one (e.g. "openid.claimed.id") is ever forwarded.
	[GeneratedRegex(@"\Aopenid\.[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
	private static partial Regex FieldName();

	#endregion
}
