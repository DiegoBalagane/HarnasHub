#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel;

/// <summary>The single definition of what the model sees, used both to train and to predict. Change anything here and
/// <see cref="Version"/> must go up, which makes every stored model unusable.</summary>
public static class RoundFeatures
{
	#region Public Fields

	/// <summary>Version of the feature list and its scaling.</summary>
	public const int Version = 1;

	#endregion

	#region Private Fields

	private static readonly (string Name, Func<RoundState, double> Value)[] Numeric =
	[
		("tAlive", s => s.TAlive / 5d),
		("ctAlive", s => s.CtAlive / 5d),
		("aliveDiff", s => (s.TAlive - s.CtAlive) / 5d),
		("tEquipment", s => s.TEquipment / 25000d),
		("ctEquipment", s => s.CtEquipment / 25000d),
		("equipmentDiff", s => (s.TEquipment - s.CtEquipment) / 25000d),
		("tHelmets", s => s.THelmets / 5d),
		("ctHelmets", s => s.CtHelmets / 5d),
		("ctDefusers", s => s.CtDefusers / 5d),
		("tHealth", s => s.THealth / 500d),
		("ctHealth", s => s.CtHealth / 500d),
		("time", s => s.SecondsIntoRound / 115d),
		("planted", s => s.BombPlanted ? 1d : 0d),
		("sincePlant", s => (s.SecondsSincePlant ?? 0f) / 40d),
		("plantedAliveDiff", s => s.BombPlanted ? (s.TAlive - s.CtAlive) / 5d : 0d),
		("plantedCtAlive", s => s.BombPlanted ? s.CtAlive / 5d : 0d),
		("plantedCtDefusers", s => s.BombPlanted ? s.CtDefusers / 5d : 0d),
		("unplantedTime", s => s.BombPlanted ? 0d : Math.Pow(s.SecondsIntoRound / 115d, 2)),
		("aliveEquipmentDiff", s => (s.TAlive - s.CtAlive) / 5d * ((s.TEquipment - s.CtEquipment) / 25000d))
	];

	private static readonly MapName[] Maps = Enum.GetValues<MapName>();

	#endregion

	#region Public Properties

	/// <summary>Feature names in vector order; map columns come last.</summary>
	public static IReadOnlyList<string> Names { get; } =
		[.. Numeric.Select(f => f.Name), .. Maps.Select(m => $"map{m}")];

	#endregion

	#region Public Methods

	/// <summary>The feature vector of a state.</summary>
	public static double[] Create(RoundState state)
	{
		var vector = new double[Names.Count];
		for (var i = 0; i < Numeric.Length; i++)
		{
			vector[i] = Numeric[i].Value(state);
		}

		if (state.Map is { } map && MapColumn(map) is var column and >= 0)
		{
			vector[column] = 1d;
		}

		return vector;
	}

	/// <summary>The column of a map's own weight, or -1 for an unknown map.</summary>
	public static int MapColumn(MapName map) => Array.IndexOf(Maps, map) is var index and >= 0 ? Numeric.Length + index : -1;

	#endregion
}
