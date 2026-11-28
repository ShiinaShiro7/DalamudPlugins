using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class HeldMapReader
{
	private const int DecipheredMapSlot = 123;

	private const long NoFrame = -1L;

	private static long cachedFrame = -1L;

	private static HeldMap? cached;

	public static bool NativeAvailable
	{
		get
		{
			if (EventItemManager.Addresses.Instance.Value != 0 && EventItemManager.Addresses.GetTreasureHuntRank.Value != 0)
			{
				return EventItemManager.Addresses.GetTreasureSpotSubKey.Value != 0;
			}
			return false;
		}
	}

	public static bool TryRead(TreasureCatalog catalog, out HeldMap held)
	{
		long num = CurrentFrame();
		if (num == -1 || num != cachedFrame)
		{
			cached = (NativeAvailable ? ReadNative() : ReadKeyItemSlot(catalog));
			cachedFrame = num;
		}
		held = cached.GetValueOrDefault();
		return cached.HasValue;
	}

	public unsafe static HeldMap? ReadNative()
	{
		if (!NativeAvailable || !Svc.ClientState.IsLoggedIn)
		{
			return null;
		}
		EventItemManager* ptr = EventItemManager.Instance();
		if (ptr == null)
		{
			return null;
		}
		uint treasureHuntRank = ptr->GetTreasureHuntRank();
		if ((treasureHuntRank > 255 || treasureHuntRank == 0) ? true : false)
		{
			return null;
		}
		return new HeldMap((byte)treasureHuntRank, ptr->GetTreasureSpotSubKey(), HeldMapSource.Native);
	}

	public unsafe static HeldMap? ReadKeyItemSlot(TreasureCatalog catalog)
	{
		if (!Svc.ClientState.IsLoggedIn || EventItemManager.Addresses.Instance.Value == 0)
		{
			return null;
		}
		EventItemManager* ptr = EventItemManager.Instance();
		if (ptr == null || !catalog.TryGetByKeyItem(KeyItemInSlot(), out var tier))
		{
			return null;
		}
		return new HeldMap(tier.Rank, *(ushort*)ptr, HeldMapSource.KeyItemSlot);
	}

	public unsafe static uint KeyItemInSlot()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return 0u;
		}
		InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(InventoryType.KeyItems);
		if (inventoryContainer == null || !inventoryContainer->IsLoaded || inventoryContainer->Size <= 123)
		{
			return 0u;
		}
		InventoryItem* inventorySlot = inventoryContainer->GetInventorySlot(123);
		if (inventorySlot != null)
		{
			return inventorySlot->ItemId;
		}
		return 0u;
	}

	private unsafe static long CurrentFrame()
	{
		Framework* ptr = Framework.Instance();
		if (ptr != null)
		{
			return ptr->FrameCounter;
		}
		return -1L;
	}
}
