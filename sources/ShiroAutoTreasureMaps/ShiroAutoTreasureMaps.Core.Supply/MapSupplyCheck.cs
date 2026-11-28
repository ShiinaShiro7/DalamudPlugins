using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal readonly record struct MapSupplyCheck(bool CanSupply, int Available, LocString Reason, bool Blocked)
{
	public static MapSupplyCheck Ready(int available)
	{
		return new MapSupplyCheck(CanSupply: true, available, default, Blocked: false);
	}

	public static MapSupplyCheck Unable(LocString reason)
	{
		return new MapSupplyCheck(CanSupply: false, 0, reason, Blocked: true);
	}

	public static MapSupplyCheck NothingToGive(LocString reason)
	{
		return new MapSupplyCheck(CanSupply: false, 0, reason, Blocked: false);
	}
}
