#region Usings

using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

/// <summary>The generator has its own enums, but its JSON is saved as a tactic, so the names must stay the same.</summary>
public class EnumParityTests
{
	#region Public Methods

	[Fact]
	public void The_phases_have_the_names_of_the_saved_ones() =>
		Assert.Empty(Enum.GetNames<PlayPhase>().Except(Enum.GetNames<TacticPhase>()));

	[Fact]
	public void The_movements_have_the_names_of_the_saved_ones() =>
		Assert.Equal(Enum.GetNames<ThrowStyle>(), Enum.GetNames<ThrowMovement>());

	#endregion
}
