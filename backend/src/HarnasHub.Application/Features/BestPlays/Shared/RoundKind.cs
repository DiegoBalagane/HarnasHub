#region Usings

using HarnasHub.Application.Features.MatchAnalysis.Shared;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Which rounds of the studied side are looked at, by what that side bought.</summary>
public enum RoundKind
{
	/// <summary>Force and full buys, without pistol rounds; what was looked at before there was a choice.</summary>
	Any = 0,
	Pistol = 1,

	/// <summary>Eco and semi-eco together.</summary>
	Eco = 2,
	Force = 3,
	Full = 4
}

/// <summary>What a <see cref="RoundKind"/> takes and how its plays are chosen.</summary>
public static class RoundKinds
{
	#region Public Methods

	/// <summary>Whether a round in which the side bought <paramref name="buy"/> is of this kind.</summary>
	public static bool Matches(this RoundKind kind, BuyType buy) => kind switch
	{
		RoundKind.Pistol => buy == BuyType.Pistol,
		RoundKind.Eco => buy is BuyType.Eco or BuyType.SemiEco,
		RoundKind.Force => buy == BuyType.Force,
		RoundKind.Full => buy == BuyType.Full,
		_ => buy is BuyType.Force or BuyType.Full
	};

	/// <summary>Pistol, eco and force rounds are few and mostly lost, so what is played most often is shown, not what wins
	/// more than expected.</summary>
	public static bool ByFrequency(this RoundKind kind) => kind is RoundKind.Pistol or RoundKind.Eco or RoundKind.Force;

	/// <summary>The rounds a result of this kind is made from. <see cref="RoundKind.Any"/> keeps them all, because the
	/// grenade ranking has always read every round.</summary>
	public static List<SideRound> OfKind(this List<SideRound> rounds, RoundKind kind) =>
		kind == RoundKind.Any ? rounds : rounds.Where(r => r.Play is not null).ToList();

	/// <summary>The kind as it follows "z 9 …": "pistolówek", "rundy eco".</summary>
	public static string CountedRounds(this RoundKind kind, int count)
	{
		var rounds = count == 1 ? "rundy" : "rund";
		return kind switch
		{
			RoundKind.Pistol => count == 1 ? "pistolówki" : "pistolówek",
			RoundKind.Eco => $"{rounds} eco",
			RoundKind.Force => $"{rounds} force",
			RoundKind.Full => $"{rounds} full buy",
			_ => $"{rounds} z zakupem"
		};
	}

	#endregion
}
