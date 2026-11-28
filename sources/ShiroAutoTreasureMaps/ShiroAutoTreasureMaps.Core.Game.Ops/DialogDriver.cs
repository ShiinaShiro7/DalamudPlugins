using ECommons;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class DialogDriver
{
	private const string SelectYesnoAddon = "SelectYesno";

	private const string SelectStringAddon = "SelectString";

	private const string TalkAddon = "Talk";

	private const int ClickThrottleMs = 500;

	private const string SelectStringThrottleKey = "ATM.Dialog.SelectString";

	private const string SelectYesnoThrottleKey = "ATM.Dialog.SelectYesno";

	private const string TalkThrottleKey = "ATM.Dialog.Talk";

	public unsafe static bool ConfirmationOpen()
	{
		AtkUnitBase* addon;
		return AddonReady("SelectYesno", out addon);
	}

	public unsafe static bool Confirm()
	{
		if (!AddonReady("SelectYesno", out var addon))
		{
			return false;
		}
		Diag("Dialog: answering Yes to the confirmation.");
		new AddonMaster.SelectYesno(addon).Yes();
		return true;
	}

	public unsafe static bool AnyOpen()
	{
		if (!AddonReady("Talk", out var addon) && !AddonReady("SelectYesno", out addon))
		{
			return AddonReady("SelectString", out addon);
		}
		return true;
	}

	public unsafe static bool AdvanceAccepting()
	{
		if (AddonReady("SelectString", out var addon))
		{
			if (EzThrottler.Throttle("ATM.Dialog.SelectString"))
			{
				SelectFirstEntry(addon);
			}
			return true;
		}
		if (AddonReady("SelectYesno", out var addon2))
		{
			if (EzThrottler.Throttle("ATM.Dialog.SelectYesno"))
			{
				Diag("Dialog: answering Yes.");
				new AddonMaster.SelectYesno(addon2).Yes();
			}
			return true;
		}
		if (AddonReady("Talk", out var addon3))
		{
			if (EzThrottler.Throttle("ATM.Dialog.Talk"))
			{
				Diag("Dialog: advancing the talk window.");
				new AddonMaster.Talk(addon3).Click();
			}
			return true;
		}
		return false;
	}

	private unsafe static void SelectFirstEntry(AtkUnitBase* addon)
	{
		AddonMaster.SelectString selectString = new AddonMaster.SelectString(addon);
		if (selectString.EntryCount != 0)
		{
			AddonMaster.SelectString.Entry entry = selectString.Entries[0];
			Diag($"Dialog: choosing '{entry.Text}' from a menu of {selectString.EntryCount}.");
			entry.Select();
		}
	}

	private unsafe static bool AddonReady(string name, out AtkUnitBase* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>(name, out addon))
		{
			return GenericHelpers.IsAddonReady(addon);
		}
		return false;
	}

	private static void Diag(string message)
	{
		RunLog.Info(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\DialogDriver.cs");
	}
}
