#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What a grenade is judged against: when the round ends, the places its phase is about, the bomb when it was
/// down and how often the grenade repeats (null when that is unknown).</summary>
public record ThrowContext(float RoundEnd, IReadOnlyList<Spot> Targets, Spot? Bomb, ThrowRepetition? Repetition)
{
	/// <summary>A pistol, eco or force round: few grenades and weak armour, so smaller effects count.</summary>
	public bool Cheap { get; init; }

	/// <summary>Share of rounds from which a smoke or a fire is a repeated one.</summary>
	public double RepeatedShare => Cheap ? BestPlaysRules.FrequentRepeatedShare : BestPlaysRules.RepeatedShare;

	/// <summary>The same for a flash or an HE.</summary>
	public double RepeatedEffectShare => Cheap ? BestPlaysRules.FrequentRepeatedEffectShare : BestPlaysRules.RepeatedEffectShare;

	/// <summary>Damage of a fire that matters by itself.</summary>
	public int FireDamage => Cheap ? BestPlaysRules.FrequentDamage : BestPlaysRules.FireDamage;

	/// <summary>Damage of an HE that matters by itself.</summary>
	public int FragDamage => Cheap ? BestPlaysRules.FrequentDamage : BestPlaysRules.FragDamage;
}

/// <summary>Whether a grenade is shown and why; the reason is read in the diagnostics.</summary>
public record ThrowVerdict(bool Keep, string Reason);

/// <summary>Tells the grenades that made a difference from the ones thrown because they were there.</summary>
public static class ThrowRelevance
{
	#region Public Methods

	/// <summary>Judges one grenade.</summary>
	public static ThrowVerdict Judge(PlayThrow thrown, ThrowContext context)
	{
		if (thrown.From.DistanceTo(thrown.Land) < BestPlaysRules.MinThrowDistance && !(thrown.EnemiesBlinded > 0))
		{
			return Drop("pod nogi");
		}

		var share = context.Repetition?.Share ?? 0d;
		return thrown.Type switch
		{
			GrenadeType.Smoke => Smoke(thrown, context, share),
			GrenadeType.Flash => Flash(thrown, context, share),
			GrenadeType.Molotov => Fire(thrown, context, share),
			GrenadeType.Frag => Frag(thrown, context, share),
			_ => Drop("inny typ")
		};
	}

	/// <summary>Order among grenades that repeat equally often.</summary>
	public static double Effect(PlayThrow thrown) =>
		(thrown.FlashKillerId is null ? 0d : 2d) + (thrown.EnemiesBlinded ?? 0) + (thrown.Damage ?? 0) / 40d;

	#endregion

	#region Private Methods

	private static ThrowVerdict Smoke(PlayThrow thrown, ThrowContext context, double share)
	{
		if (share >= context.RepeatedShare)
		{
			return Keep("powtarzalna");
		}

		if (thrown.Detonation >= context.RoundEnd)
		{
			return Drop("rozwija się po rundzie");
		}

		return context.Targets.Any(t => t.DistanceTo(thrown.Land) <= BestPlaysRules.SmokeTargetRadius)
			? Keep("przy celu fazy")
			: Drop("daleko od celu fazy");
	}

	private static ThrowVerdict Flash(PlayThrow thrown, ThrowContext context, double share)
	{
		if (thrown.FlashKillerId is not null)
		{
			return Keep("zabity oślepiony rywal");
		}

		if (thrown.EnemiesBlinded > 0 && thrown.EnemiesBlinded >= (thrown.TeammatesBlinded ?? 0))
		{
			return Keep("oślepiła rywala");
		}

		if (share >= context.RepeatedEffectShare
			&& (thrown.EnemiesBlinded is null || context.Repetition!.Blinded >= BestPlaysRules.RepeatedBlinded))
		{
			return Keep("powtarzalna");
		}

		return Drop(thrown.EnemiesBlinded > 0 ? "więcej oślepionych swoich" : "nikogo nie oślepiła");
	}

	private static ThrowVerdict Fire(PlayThrow thrown, ThrowContext context, double share)
	{
		if (thrown.Damage >= context.FireDamage)
		{
			return Keep("zadał obrażenia");
		}

		if (share >= context.RepeatedShare)
		{
			return Keep("powtarzalny");
		}

		return context.Bomb is { } bomb && bomb.DistanceTo(thrown.Land) <= BestPlaysRules.FireBombRadius
			? Keep("na bombie")
			: Drop("bez obrażeń i niepowtarzalny");
	}

	private static ThrowVerdict Frag(PlayThrow thrown, ThrowContext context, double share)
	{
		if (thrown.Damage >= context.FragDamage)
		{
			return Keep("zadał obrażenia");
		}

		return share >= context.RepeatedEffectShare
			&& (thrown.Damage is null || context.Repetition!.Damage >= BestPlaysRules.RepeatedFragDamage)
				? Keep("powtarzalny")
				: Drop("za mało obrażeń");
	}

	private static ThrowVerdict Keep(string reason) => new(true, reason);

	private static ThrowVerdict Drop(string reason) => new(false, reason);

	#endregion
}
