using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using ECommons.DalamudServices;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal sealed class TreasureCatalog
{
	private const byte UnderseaTexture = 4;

	private const byte NoTier = byte.MaxValue;

	private readonly TreasureTier[] tiers;

	private readonly byte[] indexByRank;

	private readonly FrozenDictionary<uint, byte> indexByTimewornItem;

	private readonly FrozenDictionary<uint, byte> indexByKeyItem;

	public ReadOnlySpan<TreasureTier> Tiers => tiers;

	private TreasureCatalog(TreasureTier[] tiers)
	{
		this.tiers = tiers;
		int num = 0;
		for (int i = 0; i < tiers.Length; i++)
		{
			num = Math.Max(num, tiers[i].Rank);
		}
		indexByRank = new byte[num + 1];
		Array.Fill(indexByRank, byte.MaxValue);
		Dictionary<uint, byte> dictionary = new Dictionary<uint, byte>(tiers.Length);
		Dictionary<uint, byte> dictionary2 = new Dictionary<uint, byte>(tiers.Length * 2);
		for (int j = 0; j < tiers.Length; j++)
		{
			TreasureTier treasureTier = tiers[j];
			byte b = (byte)j;
			indexByRank[treasureTier.Rank] = b;
			AddItem(dictionary, treasureTier.TimewornItemId, b);
			AddItem(dictionary2, treasureTier.KeyItemId, b);
			AddItem(dictionary2, treasureTier.PortalKeyItemId, b);
		}
		indexByTimewornItem = dictionary.ToFrozenDictionary();
		indexByKeyItem = dictionary2.ToFrozenDictionary();
	}

	public static TreasureCatalog Build()
	{
		ExcelSheet<TreasureHuntRank> excelSheet = Svc.Data.GetExcelSheet<TreasureHuntRank>();
		ExcelSheet<Item> excelSheet2 = Svc.Data.GetExcelSheet<Item>();
		List<TreasureTier> list = new List<TreasureTier>(excelSheet.Count);
		for (int i = 0; i < excelSheet.Count; i++)
		{
			TreasureHuntRank rowAt = excelSheet.GetRowAt(i);
			if (rowAt.RowId != 0 && rowAt.RowId < 255 && rowAt.ItemName.RowId != 0)
			{
				Item? rowOrDefault = excelSheet2.GetRowOrDefault(rowAt.ItemName.RowId);
				if (rowOrDefault.HasValue)
				{
					Item valueOrDefault = rowOrDefault.GetValueOrDefault();
					var (spotCount, expansion) = SurveySpots(rowAt.RowId);
					list.Add(new TreasureTier(GameGlyphs.Cover(valueOrDefault.Name.ExtractText()), rowAt.ItemName.RowId, rowAt.KeyItemName.RowId, rowAt.InstanceMap.RowId, (byte)rowAt.RowId, rowAt.MaxPartySize, spotCount, expansion, rowAt.TreasureHuntTexture == 4, !valueOrDefault.IsUntradable));
				}
			}
		}
		TreasureCatalog treasureCatalog = new TreasureCatalog(list.ToArray());
		RunLog.Debug($"Treasure catalog: {treasureCatalog.tiers.Length} map tiers read from the game data.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\TreasureCatalog.cs");
		return treasureCatalog;
	}

	public bool TryGetByRank(uint rank, out TreasureTier tier)
	{
		return TryGetAt((rank < (uint)indexByRank.Length) ? indexByRank[rank] : byte.MaxValue, out tier);
	}

	public bool TryGetByTimewornItem(uint itemId, out TreasureTier tier)
	{
		byte value;
		return TryGetAt(indexByTimewornItem.TryGetValue(itemId, out value) ? value : byte.MaxValue, out tier);
	}

	public bool TryGetTimewornIndex(uint itemId, out int index)
	{
		if (indexByTimewornItem.TryGetValue(itemId, out var value))
		{
			index = value;
			return true;
		}
		index = -1;
		return false;
	}

	public bool TryGetByKeyItem(uint itemId, out TreasureTier tier)
	{
		byte value;
		return TryGetAt(indexByKeyItem.TryGetValue(itemId, out value) ? value : byte.MaxValue, out tier);
	}

	private bool TryGetAt(byte index, out TreasureTier tier)
	{
		if (index == byte.MaxValue)
		{
			tier = default;
			return false;
		}
		tier = tiers[index];
		return true;
	}

	private static void AddItem(Dictionary<uint, byte> index, uint itemId, byte slot)
	{
		if (itemId != 0)
		{
			index.TryAdd(itemId, slot);
		}
	}

	private static (byte Count, ExpansionKind Expansion) SurveySpots(uint rank)
	{
		if (!Svc.Data.GetSubrowExcelSheet<TreasureSpot>().TryGetRow(rank, out var row))
		{
			return (Count: 0, Expansion: ExpansionKind.ARR);
		}
		int num = 0;
		ExpansionKind item = ExpansionKind.ARR;
		for (int i = 0; i < row.Count; i++)
		{
			RowRef<Level> location = row[i].Location;
			if (location.RowId == 0)
			{
				continue;
			}
			if (num == 0)
			{
				TerritoryType? territoryType = location.ValueNullable?.Territory.ValueNullable;
				if (territoryType.HasValue)
				{
					item = (ExpansionKind)Math.Min(territoryType.GetValueOrDefault().ExVersion.RowId, 5u);
				}
			}
			num++;
		}
		return (Count: (byte)Math.Min(num, 255), Expansion: item);
	}
}
