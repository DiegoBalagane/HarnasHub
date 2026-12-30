#region Usings

using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Nades.Shared;

/// <summary>Names generated for lineups without their own title. Points are the centres of Mirage zones.</summary>
public class NadeNamingTests
{
	#region Private Fields

	private const float SpawnX = 1287f / 1374f;
	private const float SpawnY = 385f / 1196f;
	private const float MidX = 790f / 1374f;
	private const float MidY = 530f / 1196f;

	#endregion

	#region Public Methods

	[Fact]
	public void Should_name_the_zones_it_goes_from_and_to()
	{
		var name = NadeNaming.Resolve("  ", MapName.Mirage, GrenadeType.Smoke, SpawnX, SpawnY, MidX, MidY);

		Assert.Equal("Dymna: T Spawn → Mid", name);
	}

	[Fact]
	public void Should_name_what_is_known_when_a_spot_is_missing()
	{
		Assert.Equal("HE na Mid", NadeNaming.Resolve(null, MapName.Mirage, GrenadeType.Frag, null, null, MidX, MidY));
		Assert.Equal("Flasha (Mirage)", NadeNaming.Resolve(null, MapName.Mirage, GrenadeType.Flash, null, null, null, null));
	}

	[Fact]
	public void Should_keep_the_authors_own_title()
	{
		var name = NadeNaming.Resolve(" Okno ", MapName.Mirage, GrenadeType.Smoke, SpawnX, SpawnY, MidX, MidY);

		Assert.Equal("Okno", name);
	}

	#endregion
}
