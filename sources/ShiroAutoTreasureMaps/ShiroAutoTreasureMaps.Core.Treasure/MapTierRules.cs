using System;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class MapTierRules
{
	public static MapTierState StateOf(Configuration configuration, in TreasureTier tier)
	{
		if (tier.Undersea)
		{
			return MapTierState.Locked;
		}
		if (!configuration.DisabledMapRanks.Contains(tier.Rank))
		{
			return MapTierState.Enabled;
		}
		return MapTierState.Disabled;
	}

	public static bool IsEnabled(Configuration configuration, in TreasureTier tier)
	{
		return StateOf(configuration, in tier) == MapTierState.Enabled;
	}

	public static void SetEnabled(Configuration configuration, in TreasureTier tier, bool enabled)
	{
		if (!tier.Undersea && (enabled ? configuration.DisabledMapRanks.Remove(tier.Rank) : configuration.DisabledMapRanks.Add(tier.Rank)))
		{
			configuration.SaveDebounced();
		}
	}

	public static int EnabledCount(ReadOnlySpan<OwnedMap> owned, Configuration configuration)
	{
		int num = 0;
		for (int i = 0; i < owned.Length; i++)
		{
			if (IsEnabled(configuration, owned[i].Tier))
			{
				num += owned[i].Count;
			}
		}
		return num;
	}

	public static bool TryPickNext(ReadOnlySpan<OwnedMap> owned, Configuration configuration, out OwnedMap pick)
	{
		bool flag = configuration.MapOrder == MapOrder.HighestFirst;
		for (int i = 0; i < owned.Length; i++)
		{
			OwnedMap ownedMap = owned[flag ? (owned.Length - 1 - i) : i];
			if (IsEnabled(configuration, ownedMap.Tier))
			{
				pick = ownedMap;
				return true;
			}
		}
		pick = default;
		return false;
	}
}
