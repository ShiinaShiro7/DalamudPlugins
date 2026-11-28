using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class MapBag
{
	private static readonly MapScanner scanner = new MapScanner(new InventoryType[4]
	{
		InventoryType.Inventory1,
		InventoryType.Inventory2,
		InventoryType.Inventory3,
		InventoryType.Inventory4
	});

	public static ReadOnlySpan<OwnedMap> Read(TreasureCatalog catalog)
	{
		return scanner.Read(catalog);
	}

	public static bool TryFind(TreasureCatalog catalog, byte rank, out OwnedMap map)
	{
		return scanner.TryFind(catalog, rank, out map);
	}
}
