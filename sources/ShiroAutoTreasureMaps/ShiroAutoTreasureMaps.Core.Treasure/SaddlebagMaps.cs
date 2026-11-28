using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class SaddlebagMaps
{
	private static readonly MapScanner scanner = new MapScanner(new InventoryType[4]
	{
		InventoryType.SaddleBag1,
		InventoryType.SaddleBag2,
		InventoryType.PremiumSaddleBag1,
		InventoryType.PremiumSaddleBag2
	});

	public static bool Loaded(TreasureCatalog catalog)
	{
		scanner.Read(catalog);
		return scanner.AnyLoaded;
	}

	public static ReadOnlySpan<OwnedMap> Read(TreasureCatalog catalog)
	{
		return scanner.Read(catalog);
	}

	public static int EnabledCount(TreasureCatalog catalog, Configuration configuration)
	{
		return MapTierRules.EnabledCount(scanner.Read(catalog), configuration);
	}

	public static bool TryPickNext(TreasureCatalog catalog, Configuration configuration, out OwnedMap pick)
	{
		ReadOnlySpan<OwnedMap> readOnlySpan = scanner.Read(catalog);
		bool flag = configuration.MapOrder == MapOrder.HighestFirst;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			OwnedMap ownedMap = readOnlySpan[flag ? (readOnlySpan.Length - 1 - i) : i];
			if (MapTierRules.IsEnabled(configuration, ownedMap.Tier) && !MapBag.TryFind(catalog, ownedMap.Tier.Rank, out var _))
			{
				pick = ownedMap;
				return true;
			}
		}
		pick = default;
		return false;
	}
}
