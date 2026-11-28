using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class LootKinds
{
	private const uint FirstCrystalItemId = 2u;

	private const uint LastCrystalItemId = 19u;

	private static FrozenSet<uint>? tomestoneItemIds;

	private static FrozenSet<uint> TomestoneItemIds => tomestoneItemIds ?? (tomestoneItemIds = ReadTomestoneItemIds());

	public static bool IsCrystal(uint itemId)
	{
		if (itemId >= 2)
		{
			return itemId <= 19;
		}
		return false;
	}

	public static bool IsTomestone(uint itemId)
	{
		return TomestoneItemIds.Contains(itemId);
	}

	public static int ItemCount(ImmutableArray<ItemGain> gains)
	{
		int num = 0;
		ReadOnlySpan<ItemGain> readOnlySpan = (gains.IsDefault ? default(ReadOnlySpan<ItemGain>) : gains.AsSpan());
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (!IsCrystal(readOnlySpan[i].ItemId) && !IsTomestone(readOnlySpan[i].ItemId))
			{
				num += readOnlySpan[i].Quantity;
			}
		}
		return num;
	}

	public static int TomestoneCount(ImmutableArray<ItemGain> gains)
	{
		int num = 0;
		ReadOnlySpan<ItemGain> readOnlySpan = (gains.IsDefault ? default(ReadOnlySpan<ItemGain>) : gains.AsSpan());
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (IsTomestone(readOnlySpan[i].ItemId))
			{
				num += readOnlySpan[i].Quantity;
			}
		}
		return num;
	}

	private static FrozenSet<uint> ReadTomestoneItemIds()
	{
		HashSet<uint> hashSet = new HashSet<uint>();
		foreach (TomestonesItem item in Svc.Data.GetExcelSheet<TomestonesItem>())
		{
			if (item.Item.RowId != 0)
			{
				hashSet.Add(item.Item.RowId);
			}
		}
		return hashSet.ToFrozenSet();
	}
}
