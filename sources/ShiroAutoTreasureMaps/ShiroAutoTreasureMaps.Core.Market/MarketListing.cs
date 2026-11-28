namespace ShiroAutoTreasureMaps.Core.Market;

internal readonly record struct MarketListing(ulong ListingId, ulong RetainerId, uint UnitPrice, uint TotalTax, uint Quantity)
{
	public long Total => (long)UnitPrice * (long)Quantity + TotalTax;
}
