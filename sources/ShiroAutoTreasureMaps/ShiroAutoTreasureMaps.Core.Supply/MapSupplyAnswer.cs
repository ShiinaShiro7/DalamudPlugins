using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal readonly record struct MapSupplyAnswer(MapSupplyOutcome Outcome, LocString Reason)
{
	public static MapSupplyAnswer Supplied => new MapSupplyAnswer(MapSupplyOutcome.Supplied, default);

	public static MapSupplyAnswer Cancelled => new MapSupplyAnswer(MapSupplyOutcome.Cancelled, default);

	public static MapSupplyAnswer Empty(LocString reason)
	{
		return new MapSupplyAnswer(MapSupplyOutcome.Empty, reason);
	}

	public static MapSupplyAnswer Failed(LocString reason)
	{
		return new MapSupplyAnswer(MapSupplyOutcome.Failed, reason);
	}
}
