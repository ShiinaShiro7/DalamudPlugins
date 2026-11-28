namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class TreasureLogMessages
{
	public const uint CannotExecute = 579u;

	public const uint ItemObtained = 1053u;

	public const uint GatheringBagsFull = 1057u;

	public const uint CofferEmpty = 1245u;

	public const uint CofferOfAnotherPlayer = 1246u;

	public const uint GatheringCannotCarryMore = 3524u;

	public const uint GatheringLimitReached = 3526u;

	public const uint Deciphered = 3750u;

	public const uint NothingToDigHere = 3751u;

	public const uint HuntTimeExpired = 3752u;

	public const uint HuntOffWithoutMap = 3753u;

	public const uint CofferSealed = 3754u;

	public const uint CofferUnlocked = 3755u;

	public const uint TrapSprung = 3756u;

	public const uint NoDecipherableMap = 3758u;

	public const uint Discovered = 3759u;

	public const uint DigWithoutMap = 3760u;

	public const uint AlreadyDiscovered = 3761u;

	public const uint DigPartyNotInArea = 3762u;

	public const uint DigBoundByDuty = 3763u;

	public const uint DigPartyBoundByDuty = 3764u;

	public const uint GuardsDefeated = 3765u;

	public const uint MapCrumbled = 3766u;

	public const uint AlreadyHoldingMap = 3767u;

	public const uint Reinforcements = 3768u;

	public const uint NoMoreFinds = 3769u;

	public const uint PortalAppeared = 3770u;

	public const uint PortalNoResponse = 3771u;

	public const uint CofferLocked = 3773u;

	public const uint PortalHandPlaced = 3774u;

	public const uint PortalPrepared = 3778u;

	public const uint PortalDeactivated = 3779u;

	public const uint DecipherBoundByDuty = 3788u;

	public const uint MapCrumbledSecondRow = 4405u;

	public const uint GatheringNoLongerAble = 5544u;

	public const uint GatheringRateZero = 5545u;

	public const uint TrapSprungSecondRow = 9361u;

	public const uint TrapSprungThirdRow = 9363u;

	public static bool IsTracked(uint logMessageId)
	{
		return NameOf(logMessageId) != null;
	}

	public static bool NamesAnItem(uint logMessageId)
	{
		switch (logMessageId)
		{
		case 1053u:
		case 3524u:
		case 3526u:
		case 5544u:
		case 5545u:
			return true;
		default:
			return false;
		}
	}

	public static string? NameOf(uint logMessageId)
	{
		return logMessageId switch
		{
			579u => "CannotExecute", 
			1053u => "ItemObtained", 
			1057u => "GatheringBagsFull", 
			1245u => "CofferEmpty", 
			1246u => "CofferOfAnotherPlayer", 
			3524u => "GatheringCannotCarryMore", 
			3526u => "GatheringLimitReached", 
			3750u => "Deciphered", 
			3751u => "NothingToDigHere", 
			3752u => "HuntTimeExpired", 
			3753u => "HuntOffWithoutMap", 
			3754u => "CofferSealed", 
			3755u => "CofferUnlocked", 
			3756u => "TrapSprung", 
			3758u => "NoDecipherableMap", 
			3759u => "Discovered", 
			3760u => "DigWithoutMap", 
			3761u => "AlreadyDiscovered", 
			3762u => "DigPartyNotInArea", 
			3763u => "DigBoundByDuty", 
			3764u => "DigPartyBoundByDuty", 
			3765u => "GuardsDefeated", 
			3766u => "MapCrumbled", 
			3767u => "AlreadyHoldingMap", 
			3768u => "Reinforcements", 
			3769u => "NoMoreFinds", 
			3770u => "PortalAppeared", 
			3771u => "PortalNoResponse", 
			3773u => "CofferLocked", 
			3774u => "PortalHandPlaced", 
			3778u => "PortalPrepared", 
			3779u => "PortalDeactivated", 
			3788u => "DecipherBoundByDuty", 
			4405u => "MapCrumbledSecondRow", 
			5544u => "GatheringNoLongerAble", 
			5545u => "GatheringRateZero", 
			9361u => "TrapSprungSecondRow", 
			9363u => "TrapSprungThirdRow", 
			_ => null, 
		};
	}
}
