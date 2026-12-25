using FluentValidation;
using HarnasHub.Application.Features.OpponentReport.Shared;

namespace HarnasHub.Application.Features.Results.GetFaceitMatchPrefill;

/// <summary>Validation rules for <see cref="GetFaceitMatchPrefillQuery"/>.</summary>
public class GetFaceitMatchPrefillQueryValidator : AbstractValidator<GetFaceitMatchPrefillQuery>
{
	#region Private Fields

	private const int MaxPlayersPerTeam = 10;

	#endregion

	#region Constructors

	public GetFaceitMatchPrefillQueryValidator()
	{
		RuleFor(x => x.MatchLink)
			.MaximumLength(1000).WithMessage("Wklejony tekst może mieć maksymalnie 1000 znaków.")
			.Must(link => FaceitLinkParser.Parse(link) is { Kind: FaceitLinkKind.Match })
			.WithMessage("Wklej link do pokoju meczowego FACEIT.");

		RuleFor(x => x.TeamASteamIds)
			.NotNull().Must(ids => ids is null || ids.Count <= MaxPlayersPerTeam).WithMessage("Za dużo graczy w drużynie A.");
		RuleFor(x => x.TeamBSteamIds)
			.NotNull().Must(ids => ids is null || ids.Count <= MaxPlayersPerTeam).WithMessage("Za dużo graczy w drużynie B.");
	}

	#endregion
}
