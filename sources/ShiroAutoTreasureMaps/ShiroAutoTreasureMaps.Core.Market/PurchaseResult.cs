namespace ShiroAutoTreasureMaps.Core.Market;

internal enum PurchaseResult : byte
{
	Bought,
	Throttled,
	ListingGone,
	UniqueHeld,
	BagFull,
	NotEnoughGil,
	OwnRetainer
}
