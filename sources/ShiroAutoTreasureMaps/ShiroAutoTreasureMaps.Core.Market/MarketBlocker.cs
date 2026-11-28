namespace ShiroAutoTreasureMaps.Core.Market;

internal enum MarketBlocker : byte
{
	None,
	Off,
	Unsupported,
	FreeTrial,
	InDuty,
	Stopped,
	NoCaps,
	AllHeld,
	BudgetSpent,
	NotEnoughGil,
	BagFull,
	BoardLocked
}
