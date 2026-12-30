#region Usings

using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Entities;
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

	// Just below the Mid zone, inside no zone.
	private const float BelowMidY = 700f / 1196f;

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
	public void Should_name_a_spot_outside_the_zones_after_the_closest_one()
	{
		Assert.Equal(
			"Dymna: T Spawn → okolice Mid",
			NadeNaming.Resolve(null, MapName.Mirage, GrenadeType.Smoke, SpawnX, SpawnY, MidX, BelowMidY));
		Assert.Equal(
			"HE w okolice Mid",
			NadeNaming.Resolve(null, MapName.Mirage, GrenadeType.Frag, null, null, MidX, BelowMidY));
		Assert.Equal(
			"Flasha z okolic Mid",
			NadeNaming.Resolve(null, MapName.Mirage, GrenadeType.Flash, MidX, BelowMidY, null, null));
	}

	[Fact]
	public void Should_not_name_a_spot_far_from_every_zone()
	{
		// The top right corner of Ancient, a few hundred pixels from the nearest zone.
		var name = NadeNaming.Resolve(null, MapName.Ancient, GrenadeType.Smoke, null, null, 1240f / 1290f, 100f / 1467f);

		Assert.Equal("Dymna (Ancient)", name);
	}

	[Theory]
	[InlineData("Dymna: T Spawn → okolice Mid", true)]
	[InlineData("Dymna z T Spawn", true)]
	[InlineData("Okno", false)]
	public void Should_recognise_generated_titles_old_and_new(string title, bool expected)
	{
		var entry = new NadeEntry
		{
			Title = title,
			MapName = MapName.Mirage,
			Type = GrenadeType.Smoke,
			ThrowX = SpawnX,
			ThrowY = SpawnY,
			LandingX = MidX,
			LandingY = BelowMidY
		};

		Assert.Equal(expected, NadeNaming.IsAutomatic(entry));
	}

	[Fact]
	public void Should_keep_the_authors_own_title()
	{
		var name = NadeNaming.Resolve(" Okno ", MapName.Mirage, GrenadeType.Smoke, SpawnX, SpawnY, MidX, MidY);

		Assert.Equal("Okno", name);
	}

	#endregion
}
