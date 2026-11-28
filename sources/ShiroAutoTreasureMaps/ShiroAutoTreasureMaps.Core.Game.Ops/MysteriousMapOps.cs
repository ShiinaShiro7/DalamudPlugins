using System;
using System.Numerics;
using ECommons;
using ECommons.DalamudServices;
using ECommons.ExcelServices.Sheets;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class MysteriousMapOps
{
	private sealed record Texts(uint QuestId, uint MapItemId, uint TomestoneItemId, uint Price, string TomestoneName, string MenuEntry, string[] PromptFragments, string Yes)
	{
		public static Texts Read()
		{
			uint num = 66998u;
			uint num2 = 7884u;
			uint kind = 1u;
			uint num3 = 75u;
			string text = string.Empty;
			CustomTalk? rowOrDefault = Svc.Data.GetExcelSheet<CustomTalk>().GetRowOrDefault(721068u);
			if (rowOrDefault.HasValue)
			{
				CustomTalk valueOrDefault = rowOrDefault.GetValueOrDefault();
				text = GameText.Fold(valueOrDefault.MainOption.ExtractText());
				for (int i = 0; i < valueOrDefault.Script.Count; i++)
				{
					uint scriptArg = valueOrDefault.Script[i].ScriptArg;
					switch (valueOrDefault.Script[i].ScriptInstruction.ExtractText())
					{
					case "QUEST_JOB_REL_003":
						num = scriptArg;
						break;
					case "ITEM_RELIC_TREASURE_MAP":
						num2 = scriptArg;
						break;
					case "TOMESTONE":
						kind = scriptArg;
						break;
					case "NUM_OF_TOMESTONES":
						num3 = scriptArg;
						break;
					}
				}
			}
			uint num4 = TomestoneItemOf(kind);
			string text2 = Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(num4)?.Name.ExtractText() ?? string.Empty;
			var (array, text3) = ReadPrompt();
			RunLog.Debug($"Mysterious Map texts: quest {num}, map {num2}, tomestone {num4} '{text2}' x{num3}, menu '{text}', prompt fragments '{string.Join("' '", array)}', yes '{text3}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
			return new Texts(num, num2, num4, num3, text2, text, array, text3);
		}

		private static uint TomestoneItemOf(uint kind)
		{
			ExcelSheet<TomestonesItem> excelSheet = Svc.Data.GetExcelSheet<TomestonesItem>();
			for (int i = 0; i < excelSheet.Count; i++)
			{
				TomestonesItem rowAt = excelSheet.GetRowAt(i);
				if (rowAt.Tomestones.RowId == kind && rowAt.Item.RowId != 0)
				{
					return rowAt.Item.RowId;
				}
			}
			return 28u;
		}

		private static (string[] Fragments, string Yes) ReadPrompt()
		{
			try
			{
				ExcelSheet<QuestDialogueText> excelSheet = Svc.Data.GetExcelSheet<QuestDialogueText>(null, "custom/001/CmnDefRelicWeapon030GetTreasureMap_00172");
				QuestDialogueText? rowOrDefault = excelSheet.GetRowOrDefault(1u);
				string[] item = ((!rowOrDefault.HasValue) ? Array.Empty<string>() : GameText.FixedFragments(rowOrDefault.GetValueOrDefault().Value));
				string item2 = GameText.Fold(excelSheet.GetRowOrDefault(2u)?.Value.ExtractText() ?? string.Empty);
				return (Fragments: item, Yes: item2);
			}
			catch (Exception exception)
			{
				RunLog.Warning(exception, "Mysterious Map: the text sheet custom/001/CmnDefRelicWeapon030GetTreasureMap_00172 could not be read", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
				return (Fragments: Array.Empty<string>(), Yes: string.Empty);
			}
		}
	}

	public const int NoEntry = -1;

	public const uint VendorBaseId = 1008119u;

	public const uint TerritoryId = 156u;

	public const uint AetheryteId = 24u;

	private const uint ExchangeTalkId = 721068u;

	private const string TextSheet = "custom/001/CmnDefRelicWeapon030GetTreasureMap_00172";

	private const uint PromptRow = 1u;

	private const uint YesRow = 2u;

	private const string QuestArgument = "QUEST_JOB_REL_003";

	private const string MapArgument = "ITEM_RELIC_TREASURE_MAP";

	private const string TomestoneArgument = "TOMESTONE";

	private const string PriceArgument = "NUM_OF_TOMESTONES";

	private const uint KnownQuestId = 66998u;

	private const uint KnownMapItemId = 7884u;

	private const uint KnownTomestoneKind = 1u;

	private const uint KnownTomestoneItemId = 28u;

	private const uint KnownPrice = 75u;

	private const string SelectStringAddon = "SelectString";

	private const string SelectIconStringAddon = "SelectIconString";

	private const string SelectYesnoAddon = "SelectYesno";

	private const int ClickThrottleMs = 500;

	private const string MenuThrottleKey = "ATM.Mysterious.Menu";

	private const string YesThrottleKey = "ATM.Mysterious.Yes";

	public static readonly Vector3 VendorPosition = new Vector3(62.36f, 31.29f, -739.96f);

	private static Texts? texts;

	private static Texts Sheet => texts ?? (texts = Texts.Read());

	public static uint MapItemId => Sheet.MapItemId;

	public static int Price => (int)Sheet.Price;

	public static string TomestoneName => Sheet.TomestoneName;

	public static bool QuestComplete()
	{
		return QuestManager.IsQuestComplete(Sheet.QuestId);
	}

	public unsafe static int TomestonesHeld()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		InventoryContainer* ptr2 = ((ptr == null) ? null : ptr->GetInventoryContainer(InventoryType.Currency));
		if (ptr2 == null || !ptr2->IsLoaded)
		{
			return 0;
		}
		uint tomestoneItemId = Sheet.TomestoneItemId;
		int num = 0;
		for (int i = 0; i < ptr2->Size; i++)
		{
			InventoryItem* inventorySlot = ptr2->GetInventorySlot(i);
			if (inventorySlot != null && inventorySlot->ItemId == tomestoneItemId)
			{
				num += inventorySlot->Quantity;
			}
		}
		return num;
	}

	public unsafe static bool MenuOpen()
	{
		if (!TryGetReady("SelectString", out var addon))
		{
			return TryGetReady("SelectIconString", out addon);
		}
		return true;
	}

	public unsafe static string[] MenuEntries()
	{
		if (TryGetReady("SelectString", out var addon))
		{
			AddonMaster.SelectString.Entry[] entries = new AddonMaster.SelectString(addon).Entries;
			string[] array = new string[entries.Length];
			for (int i = 0; i < entries.Length; i++)
			{
				array[i] = entries[i].Text;
			}
			return array;
		}
		if (TryGetReady("SelectIconString", out var addon2))
		{
			AddonMaster.SelectIconString.Entry[] entries2 = new AddonMaster.SelectIconString(addon2).Entries;
			string[] array2 = new string[entries2.Length];
			for (int j = 0; j < entries2.Length; j++)
			{
				array2[j] = entries2[j].Text;
			}
			return array2;
		}
		return Array.Empty<string>();
	}

	public static int FindExchangeEntry(ReadOnlySpan<string> entries)
	{
		return Find(entries, Sheet.MenuEntry);
	}

	public static bool ChooseExchange(int entry)
	{
		if (!EzThrottler.Check("ATM.Mysterious.Menu") || !MenuOpen())
		{
			return false;
		}
		string[] array = MenuEntries();
		if (entry < 0 || entry >= array.Length || !GameText.Same(Sheet.MenuEntry, array[entry]))
		{
			return false;
		}
		EzThrottler.Throttle("ATM.Mysterious.Menu");
		RunLog.Info($"Mysterious Map: choosing menu entry {entry}, '{array[entry]}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
		SelectEntry(entry);
		return true;
	}

	public static bool ConfirmationShown(out string shownText)
	{
		shownText = ConfirmationText();
		return ShowsPrompt(shownText);
	}

	public unsafe static string ConfirmationText()
	{
		if (TryGetReady("SelectYesno", out var addon))
		{
			return new AddonMaster.SelectYesno(addon).Text;
		}
		if (!TryGetReady("SelectString", out var addon2))
		{
			return string.Empty;
		}
		return new AddonMaster.SelectString(addon2).Text;
	}

	public unsafe static bool AnswerYes()
	{
		if (!EzThrottler.Check("ATM.Mysterious.Yes"))
		{
			return false;
		}
		if (TryGetReady("SelectYesno", out var addon))
		{
			AddonMaster.SelectYesno selectYesno = new AddonMaster.SelectYesno(addon);
			if (!ShowsPrompt(selectYesno.Text))
			{
				return false;
			}
			EzThrottler.Throttle("ATM.Mysterious.Yes");
			RunLog.Info("Mysterious Map: answering Yes to '" + selectYesno.Text + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
			selectYesno.Yes();
			return true;
		}
		if (!TryGetReady("SelectString", out var addon2))
		{
			return false;
		}
		AddonMaster.SelectString selectString = new AddonMaster.SelectString(addon2);
		if (!ShowsPrompt(selectString.Text))
		{
			return false;
		}
		string[] array = MenuEntries();
		int num = Find(array, Sheet.Yes);
		if (num == -1)
		{
			return false;
		}
		EzThrottler.Throttle("ATM.Mysterious.Yes");
		RunLog.Info($"Mysterious Map: choosing '{array[num]}' for '{selectString.Text}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
		selectString.Entries[num].Select();
		return true;
	}

	public unsafe static bool DeclineConfirmation()
	{
		if (!EzThrottler.Check("ATM.Mysterious.Yes"))
		{
			return false;
		}
		if (TryGetReady("SelectYesno", out var addon))
		{
			AddonMaster.SelectYesno selectYesno = new AddonMaster.SelectYesno(addon);
			if (!ShowsPrompt(selectYesno.Text))
			{
				return false;
			}
			RunLog.Info("Mysterious Map: answering No to '" + selectYesno.Text + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
			selectYesno.No();
			return true;
		}
		if (!TryGetReady("SelectString", out var addon2))
		{
			return false;
		}
		AddonMaster.SelectString selectString = new AddonMaster.SelectString(addon2);
		AddonMaster.SelectString.Entry[] entries = selectString.Entries;
		if (entries.Length == 0 || !ShowsPrompt(selectString.Text))
		{
			return false;
		}
		RunLog.Info($"Mysterious Map: choosing '{entries[^1].Text}' for '{selectString.Text}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
		entries[^1].Select();
		return true;
	}

	public static void LeaveMenu()
	{
		if (EzThrottler.Check("ATM.Mysterious.Menu"))
		{
			string[] array = MenuEntries();
			if (array.Length != 0)
			{
				EzThrottler.Throttle("ATM.Mysterious.Menu");
				RunLog.Info("Mysterious Map: leaving the menu through its last entry, '" + array[^1] + "'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\MysteriousMapOps.cs");
				SelectEntry(array.Length - 1);
			}
		}
	}

	private unsafe static void SelectEntry(int entry)
	{
		AtkUnitBase* addon2;
		if (TryGetReady("SelectString", out var addon))
		{
			new AddonMaster.SelectString(addon).Entries[entry].Select();
		}
		else if (TryGetReady("SelectIconString", out addon2))
		{
			new AddonMaster.SelectIconString(addon2).Entries[entry].Select();
		}
	}

	private static int Find(ReadOnlySpan<string> entries, string wanted)
	{
		if (wanted.Length == 0)
		{
			return -1;
		}
		for (int i = 0; i < entries.Length; i++)
		{
			if (GameText.Same(wanted, entries[i]))
			{
				return i;
			}
		}
		return -1;
	}

	private static bool ShowsPrompt(string shown)
	{
		string[] promptFragments = Sheet.PromptFragments;
		if (promptFragments.Length == 0 || shown.Length == 0)
		{
			return false;
		}
		string folded = GameText.Fold(shown);
		for (int i = 0; i < promptFragments.Length; i++)
		{
			if (!GameText.Contains(folded, promptFragments[i]))
			{
				return false;
			}
		}
		return true;
	}

	private unsafe static bool TryGetReady(string addonName, out AtkUnitBase* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>(addonName, out addon))
		{
			return GenericHelpers.IsAddonReady(addon);
		}
		return false;
	}
}
