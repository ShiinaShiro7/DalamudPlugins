using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class InventoryOps
{
	public static bool HasFreeBagSlot()
	{
		return FreeBagSlots() != 0;
	}

	public unsafe static uint FreeBagSlots()
	{
		InventoryManager* inventoryManager = InventoryManager.Instance();
		if (inventoryManager != null)
		{
			return inventoryManager->GetEmptySlotsInBag();
		}
		return 0u;
	}
}
