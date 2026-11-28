using System;
using ECommons;
using ECommons.DalamudServices;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class SaddlebagOps
{
	public const int NoEntry = -1;

	private const string WindowAddon = "InventoryBuddy";

	private const string MenuAddon = "ContextMenu";

	private const uint RemoveAllRow = 887u;

	private const uint AddAllRow = 881u;

	private const int ClickThrottleMs = 600;

	private const int ItemMenuUnknownArgument = 0;

	private const string OpenThrottleKey = "ATM.Saddlebag.Open";

	private const string ItemMenuThrottleKey = "ATM.Saddlebag.ItemMenu";

	private const string ChooseThrottleKey = "ATM.Saddlebag.Choose";

	private static string? removeAllText;

	private static string? addAllText;

	private static string RemoveAllText => removeAllText ?? (removeAllText = GameText.Fold(Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(887u)?.Text.ExtractText() ?? string.Empty));

	private static string AddAllText => addAllText ?? (addAllText = GameText.Fold(Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(881u)?.Text.ExtractText() ?? string.Empty));

	public unsafe static bool IsOpen()
	{
		AtkUnitBase* addon;
		return TryGetReady("InventoryBuddy", out addon);
	}

	public static bool OpenAndShown()
	{
		if (IsOpen())
		{
			return true;
		}
		Open();
		return false;
	}

	public static bool ItemMenuShown(InventoryType container, ushort slot)
	{
		if (MenuShows(container, slot))
		{
			return true;
		}
		if (MenuOpen())
		{
			NpcInteraction.Close("ContextMenu");
			return false;
		}
		OpenItemMenu(container, slot);
		return false;
	}

	public unsafe static string[] MenuEntries()
	{
		if (!TryGetReady("ContextMenu", out var addon))
		{
			return Array.Empty<string>();
		}
		AddonMaster.ContextMenu.Entry[] entries = new AddonMaster.ContextMenu(addon).Entries;
		string[] array = new string[entries.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = entries[i].Text;
		}
		return array;
	}

	public static int FindRemoveAll(ReadOnlySpan<string> entries)
	{
		string text = RemoveAllText;
		if (text.Length == 0)
		{
			return -1;
		}
		for (int i = 0; i < entries.Length; i++)
		{
			if (GameText.Same(text, entries[i]))
			{
				return i;
			}
		}
		return -1;
	}

	public unsafe static bool ChooseRemoveAll(int entry)
	{
		if (!TryGetReady("ContextMenu", out var addon) || !EzThrottler.Throttle("ATM.Saddlebag.Choose", 600))
		{
			return false;
		}
		AddonMaster.ContextMenu.Entry[] entries = new AddonMaster.ContextMenu(addon).Entries;
		if (entry < 0 || entry >= entries.Length || !GameText.Same(RemoveAllText, entries[entry].Text))
		{
			RunLog.Warning($"Saddlebag: menu entry {entry} no longer reads '{RemoveAllText}'; nothing chosen.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
			return false;
		}
		if (!entries[entry].Select())
		{
			return false;
		}
		RunLog.Info($"Saddlebag: choosing menu entry {entry}, '{entries[entry].Text}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
		return true;
	}

	public static int FindAddAll(ReadOnlySpan<string> entries)
	{
		for (int i = 0; i < entries.Length; i++)
		{
			if (IsAddAll(entries[i]))
			{
				return i;
			}
		}
		return -1;
	}

	public unsafe static bool ChooseAddAll(int entry)
	{
		if (!TryGetReady("ContextMenu", out var addon) || !EzThrottler.Throttle("ATM.Saddlebag.Choose", 600))
		{
			return false;
		}
		AddonMaster.ContextMenu.Entry[] entries = new AddonMaster.ContextMenu(addon).Entries;
		if (entry < 0 || entry >= entries.Length || !IsAddAll(entries[entry].Text))
		{
			RunLog.Warning($"Saddlebag: menu entry {entry} is not an Add All entry; nothing chosen.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
			return false;
		}
		if (!entries[entry].Select())
		{
			return false;
		}
		RunLog.Info($"Saddlebag: choosing Add All menu entry {entry}, '{entries[entry].Text}'.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
		return true;
	}

	private static bool IsAddAll(string entryText)
	{
		string text = AddAllText;
		return text.Length > 0 && GameText.Same(text, entryText);
	}

	public static void CloseMenuNow()
	{
		CloseNow("ContextMenu");
	}

	public static void CloseNow()
	{
		CloseNow("InventoryBuddy");
	}

	private unsafe static bool MenuOpen()
	{
		AtkUnitBase* addon;
		return TryGetReady("ContextMenu", out addon);
	}

	private unsafe static bool MenuShows(InventoryType container, ushort slot)
	{
		AgentInventoryContext* ptr = AgentInventoryContext.Instance();
		if (ptr != null && MenuOpen() && ptr->TargetInventoryId == container)
		{
			return ptr->TargetInventorySlotId == slot;
		}
		return false;
	}

	private unsafe static void Open()
	{
		if (EzThrottler.Throttle("ATM.Saddlebag.Open", 600))
		{
			AgentModule* ptr = AgentModule.Instance();
			AgentInterface* ptr2 = ((ptr == null) ? null : ptr->GetAgentByInternalId(AgentId.InventoryBuddy));
			if (ptr2 == null)
			{
				RunLog.Warning("Saddlebag: the saddlebag agent is missing, so the window cannot open.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
				return;
			}
			RunLog.Info($"Saddlebag: opening the chocobo saddlebag (agent active {ptr2->IsAgentActive()}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
			ptr2->Show();
		}
	}

	private unsafe static void OpenItemMenu(InventoryType container, ushort slot)
	{
		if (TryGetReady("InventoryBuddy", out var addon) && EzThrottler.Throttle("ATM.Saddlebag.ItemMenu", 600))
		{
			AgentInventoryContext* ptr = AgentInventoryContext.Instance();
			if (ptr != null)
			{
				RunLog.Info($"Saddlebag: opening the item menu of {container} slot {slot} (window addon {addon->Id}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
				ptr->OpenForItemSlot(container, slot, 0, addon->Id);
			}
		}
	}

	private unsafe static void CloseNow(string addonName)
	{
		if (TryGetReady(addonName, out var addon))
		{
			RunLog.Info("Saddlebag: closing " + addonName + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\SaddlebagOps.cs");
			addon->Close(fireCallback: true);
		}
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
