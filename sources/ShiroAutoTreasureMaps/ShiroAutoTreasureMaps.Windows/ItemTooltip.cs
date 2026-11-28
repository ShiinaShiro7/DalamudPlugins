using ECommons;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ShiroAutoTreasureMaps.Windows;

internal static class ItemTooltip
{
	private const string HostAddon = "_ScreenText";

	private static uint hovered;

	private static bool shown;

	public static void Hover(uint itemId)
	{
		hovered = itemId;
	}

	public static void Update()
	{
		if (hovered != 0)
		{
			Show(hovered);
		}
		else
		{
			Hide();
		}
		hovered = 0u;
	}

	public unsafe static void Hide()
	{
		hovered = 0u;
		if (shown)
		{
			shown = false;
			if (GenericHelpers.TryGetAddonByName<AtkUnitBase>("_ScreenText", out var AddonPtr))
			{
				AtkStage.Instance()->TooltipManager.HideTooltip(AddonPtr->Id);
			}
		}
	}

	private unsafe static void Show(uint itemId)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>("_ScreenText", out var AddonPtr))
		{
			AtkTooltipManager.AtkTooltipArgs* ptr = stackalloc AtkTooltipManager.AtkTooltipArgs[1];
			ptr->Ctor();
			ptr->ItemArgs.Kind = DetailKind.ItemId;
			ptr->ItemArgs.ItemId = (int)itemId;
			AtkStage.Instance()->TooltipManager.ShowTooltip(AtkTooltipType.Item, AddonPtr->Id, AddonPtr->RootNode, ptr, null);
			shown = true;
		}
	}
}
