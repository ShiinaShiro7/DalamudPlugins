using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Stats;
using ECommons;
using ECommons.DalamudServices;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class LureDialog
{
	private const string AddonName = "TreasureHighLow";

	private const int CurrentListIndex = 4;

	private const int EntryStride = 9;

	private const int MaxEntries = 12;

	private const int NameOffset = 2;

	private static Dictionary<string, uint>? rareByName;

	public unsafe static bool Open()
	{
		AtkUnitBase* addon;
		return TryGet(out addon);
	}

	public unsafe static bool OpenCoffer()
	{
		if (!TryGet(out var addon))
		{
			return false;
		}
		AddonMaster.TreasureHighLow treasureHighLow = new AddonMaster.TreasureHighLow(addon);
		if (treasureHighLow.OpenChestButton == null || !treasureHighLow.OpenChestButton->IsEnabled)
		{
			return false;
		}
		treasureHighLow.OpenChest();
		return true;
	}

	public unsafe static bool Challenge()
	{
		if (!TryGet(out var addon))
		{
			return false;
		}
		AddonMaster.TreasureHighLow treasureHighLow = new AddonMaster.TreasureHighLow(addon);
		if (treasureHighLow.TryLuckButton == null || !treasureHighLow.TryLuckButton->IsEnabled)
		{
			return false;
		}
		treasureHighLow.TryLuck();
		return true;
	}

	public unsafe static bool TryReadRareLoot(out List<uint> rare, out int entries)
	{
		rare = new List<uint>();
		entries = 0;
		if (!TryGet(out var addon) || addon->AtkValues == null || addon->AtkValuesCount <= 4)
		{
			return false;
		}
		AtkValue* atkValues = addon->AtkValues;
		AtkValue atkValue = atkValues[4];
		if (atkValue.Type != AtkValueType.UInt || atkValue.UInt > 12)
		{
			return false;
		}
		Dictionary<string, uint> dictionary = RareByName();
		for (int i = 0; i < atkValue.UInt; i++)
		{
			int num = 4 + i * 9;
			if (num + 2 >= addon->AtkValuesCount)
			{
				return false;
			}
			AtkValue atkValue2 = atkValues[num + 2];
			AtkValueType type = atkValue2.Type;
			bool flag = ((type == AtkValueType.String || type == AtkValueType.ConstString || type == AtkValueType.ManagedString) ? true : false);
			if (!flag || !atkValue2.String.HasValue)
			{
				continue;
			}
			string text = new ReadOnlySeStringSpan(atkValue2.String.AsSpan()).ExtractText();
			if (text.Length != 0)
			{
				entries++;
				if (dictionary.TryGetValue(text, out var value) && !rare.Contains(value))
				{
					rare.Add(value);
				}
			}
		}
		return entries > 0;
	}

	private static Dictionary<string, uint> RareByName()
	{
		Dictionary<string, uint> dictionary = rareByName;
		if (dictionary != null)
		{
			return dictionary;
		}
		dictionary = new Dictionary<string, uint>();
		ExcelSheet<Item> excelSheet = Svc.Data.GetExcelSheet<Item>();
		ReadOnlySpan<uint> allItems = RareLoot.AllItems;
		for (int i = 0; i < allItems.Length; i++)
		{
			uint num = allItems[i];
			Item? rowOrDefault = excelSheet.GetRowOrDefault(num);
			if (rowOrDefault.HasValue)
			{
				dictionary.TryAdd(rowOrDefault.GetValueOrDefault().Name.ExtractText(), num);
			}
		}
		rareByName = dictionary;
		return dictionary;
	}

	private unsafe static bool TryGet(out AtkUnitBase* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>("TreasureHighLow", out addon))
		{
			return GenericHelpers.IsAddonReady(addon);
		}
		return false;
	}
}
