using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.System.Framework;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal sealed class MapScanner(InventoryType[] containers)
{
	private const long NoFrame = -1L;

	private readonly InventoryType[] containers = containers;

	private long cachedFrame = -1L;

	private OwnedMap[] owned = Array.Empty<OwnedMap>();

	private int ownedCount;

	private int[] counts = Array.Empty<int>();

	private InventoryType[] firstContainers = Array.Empty<InventoryType>();

	private ushort[] firstSlots = Array.Empty<ushort>();

	public bool AnyLoaded { get; private set; }

	public ReadOnlySpan<OwnedMap> Read(TreasureCatalog catalog)
	{
		long num = CurrentFrame();
		if (num == -1 || num != cachedFrame)
		{
			Scan(catalog);
			cachedFrame = num;
		}
		return owned.AsSpan(0, ownedCount);
	}

	public bool TryFind(TreasureCatalog catalog, byte rank, out OwnedMap map)
	{
		ReadOnlySpan<OwnedMap> readOnlySpan = Read(catalog);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i].Tier.Rank == rank)
			{
				map = readOnlySpan[i];
				return true;
			}
		}
		map = default;
		return false;
	}

	private unsafe void Scan(TreasureCatalog catalog)
	{
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		EnsureCapacity(tiers.Length);
		Array.Clear(counts);
		ownedCount = 0;
		AnyLoaded = false;
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return;
		}
		for (int i = 0; i < containers.Length; i++)
		{
			InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(containers[i]);
			if (inventoryContainer == null || !inventoryContainer->IsLoaded)
			{
				continue;
			}
			AnyLoaded = true;
			for (int j = 0; j < inventoryContainer->Size; j++)
			{
				InventoryItem* inventorySlot = inventoryContainer->GetInventorySlot(j);
				if (inventorySlot != null && inventorySlot->ItemId != 0 && catalog.TryGetTimewornIndex(inventorySlot->ItemId, out var index))
				{
					if (counts[index] == 0)
					{
						firstContainers[index] = containers[i];
						firstSlots[index] = (ushort)j;
					}
					counts[index] += inventorySlot->Quantity;
				}
			}
		}
		for (int k = 0; k < tiers.Length; k++)
		{
			if (counts[k] > 0)
			{
				owned[ownedCount++] = new OwnedMap(tiers[k], counts[k], firstContainers[k], firstSlots[k]);
			}
		}
	}

	private void EnsureCapacity(int tierCount)
	{
		if (counts.Length != tierCount)
		{
			owned = new OwnedMap[tierCount];
			counts = new int[tierCount];
			firstContainers = new InventoryType[tierCount];
			firstSlots = new ushort[tierCount];
		}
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
