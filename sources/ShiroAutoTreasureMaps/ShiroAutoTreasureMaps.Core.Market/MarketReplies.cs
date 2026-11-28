namespace ShiroAutoTreasureMaps.Core.Market;

internal static class MarketReplies
{
	public const int RequestRateLimited = 1879048195;

	private const uint Success = 0u;

	private const uint PurchaseWaitAndRetry = 387u;

	private const uint PurchaseInventoryFull = 388u;

	private const uint PurchaseUniqueHeld = 389u;

	private const uint TransactionWaitAndRetry = 391u;

	private const uint InsufficientGil = 392u;

	private const uint OwnRetainerListing = 468u;

	public static PurchaseResult Classify(uint messageId)
	{
		switch (messageId)
		{
		case 0u:
			return PurchaseResult.Bought;
		case 387u:
		case 391u:
			return PurchaseResult.Throttled;
		case 388u:
			return PurchaseResult.BagFull;
		case 389u:
			return PurchaseResult.UniqueHeld;
		case 392u:
			return PurchaseResult.NotEnoughGil;
		case 468u:
			return PurchaseResult.OwnRetainer;
		default:
			return PurchaseResult.ListingGone;
		}
	}
}
