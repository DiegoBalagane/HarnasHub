#region Usings

using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>Where one player was in every second of a round, packed to 14 bytes a second: the rounds of every pro demo of
/// a map are held at once, because the sites are only known after the last one is read.</summary>
public sealed class PlayerLine
{
	#region Private Fields

	private readonly List<Stretch> _stretches;

	#endregion

	#region Constructors

	/// <summary>Packs the tracks of one player in one round; there is more than one after a reconnect.</summary>
	public PlayerLine(long id, bool hasAwp, IEnumerable<DemoPlayerTrack> tracks)
	{
		Id = id;
		HasAwp = hasAwp;
		_stretches = tracks
			.Where(t => t.Radar is not null && t.Health.Count > 0)
			.OrderBy(t => t.StartSecond)
			.Select(t => new Stretch(t.StartSecond, t.World.Select(ToShort).ToArray(), t.Radar!.ToArray()))
			.ToList();
	}

	#endregion

	#region Public Properties

	/// <summary>The player's number within the match.</summary>
	public long Id { get; }

	/// <summary>Whether the player bought or kept an AWP this round.</summary>
	public bool HasAwp { get; }

	/// <summary>The last second the player was seen alive; -1 when never.</summary>
	public int LastSecond => _stretches.Count == 0 ? -1 : _stretches.Max(s => s.Start + s.Length - 1);

	#endregion

	#region Public Methods

	/// <summary>The position at a second, or null when the player was dead or not seen.</summary>
	public Spot? At(int second)
	{
		foreach (var stretch in _stretches)
		{
			var i = second - stretch.Start;
			if (i >= 0 && i < stretch.Length)
			{
				return new Spot(
					stretch.World[i * 3], stretch.World[i * 3 + 1], stretch.World[i * 3 + 2],
					stretch.Radar[i * 2], stretch.Radar[i * 2 + 1]);
			}
		}

		return null;
	}

	#endregion

	#region Private Methods

	// Map coordinates stay within ±16384.
	private static short ToShort(int value) => (short)Math.Clamp(value, short.MinValue, short.MaxValue);

	#endregion

	#region Private Types

	private sealed record Stretch(int Start, short[] World, float[] Radar)
	{
		public int Length => Radar.Length / 2;
	}

	#endregion
}
