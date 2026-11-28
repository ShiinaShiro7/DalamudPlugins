using System.Collections.Generic;
using System.Collections.Immutable;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class BagSnapshot
{
	public const uint HighQualityOffset = 1000000u;

	private const uint GilItemId = 1u;

	private static readonly InventoryType[] Containers = new InventoryType[6]
	{
		InventoryType.Inventory1,
		InventoryType.Inventory2,
		InventoryType.Inventory3,
		InventoryType.Inventory4,
		InventoryType.Crystals,
		InventoryType.Currency
	};

	public unsafe static Dictionary<uint, int> Capture()
	{
		Dictionary<uint, int> dictionary = new Dictionary<uint, int>();
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return dictionary;
		}
		for (int i = 0; i < Containers.Length; i++)
		{
			InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(Containers[i]);
			if (inventoryContainer == null || !inventoryContainer->IsLoaded)
			{
				continue;
			}
			for (int j = 0; j < inventoryContainer->Size; j++)
			{
				InventoryItem* inventorySlot = inventoryContainer->GetInventorySlot(j);
				if (inventorySlot != null && inventorySlot->ItemId != 0)
				{
					uint key = Key(inventorySlot->ItemId, inventorySlot->IsHighQuality());
					dictionary[key] = dictionary.GetValueOrDefault(key) + inventorySlot->Quantity;
				}
			}
		}
		return dictionary;
	}

	public unsafe static long Fingerprint()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return 0L;
		}
		long num = 0L;
		for (int i = 0; i < Containers.Length; i++)
		{
			InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(Containers[i]);
			if (inventoryContainer == null || !inventoryContainer->IsLoaded)
			{
				continue;
			}
			for (int j = 0; j < inventoryContainer->Size; j++)
			{
				InventoryItem* inventorySlot = inventoryContainer->GetInventorySlot(j);
				if (inventorySlot != null && inventorySlot->ItemId != 0)
				{
					num += ((long)inventorySlot->ItemId * 2654435761L) ^ inventorySlot->Quantity;
				}
			}
		}
		return num;
	}

	public static uint Key(uint itemId, bool highQuality)
	{
		if (!highQuality)
		{
			return itemId;
		}
		return itemId + 1000000;
	}

	public static uint ItemIdOf(uint key)
	{
		if (key < 1000000)
		{
			return key;
		}
		return key - 1000000;
	}

	public static bool IsHighQualityKey(uint key)
	{
		return key >= 1000000;
	}

	public static (int Gil, ImmutableArray<ItemGain> Items) Gains(Dictionary<uint, int> before, Dictionary<uint, int> after)
	{
		int item = 0;
		Dictionary<uint, int> dictionary = new Dictionary<uint, int>();
		foreach (var (num, num2) in KeyedGains(before, after))
		{
			if (num == 1)
			{
				item = num2;
				continue;
			}
			uint key = ItemIdOf(num);
			dictionary[key] = dictionary.GetValueOrDefault(key) + num2;
		}
		ImmutableArray<ItemGain>.Builder builder = ImmutableArray.CreateBuilder<ItemGain>(dictionary.Count);
		foreach (var (itemId, quantity) in dictionary)
		{
			builder.Add(new ItemGain(itemId, quantity));
		}
		return (Gil: item, Items: builder.ToImmutable());
	}

	public static List<(uint Key, int Gained)> KeyedGains(Dictionary<uint, int> before, Dictionary<uint, int> after)
	{
		List<(uint, int)> list = new List<(uint, int)>();
		foreach (var (num3, num4) in after)
		{
			int num5 = num4 - before.GetValueOrDefault(num3);
			if (num5 > 0)
			{
				list.Add((num3, num5));
			}
		}
		return list;
	}
}
