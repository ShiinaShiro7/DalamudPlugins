namespace ShiroAutoTreasureMaps.Core.Market;

internal readonly record struct MarketCheck(MarketBlocker Blocker, int Available)
{
	public bool CanBuy => Blocker == MarketBlocker.None;
}
