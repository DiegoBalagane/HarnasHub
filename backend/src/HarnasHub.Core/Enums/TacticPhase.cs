namespace HarnasHub.Core.Enums;

/// <summary>What a tactic step is about; the UI labels live in the frontend.</summary>
public enum TacticPhase
{
	Setup = 0,
	MidControl = 1,
	MapControl = 2,
	ExecuteA = 3,
	ExecuteB = 4,
	Plant = 5,
	PostPlant = 6,
	Rotation = 7,
	Hold = 8,
	Retake = 9,
	Other = 10
}
