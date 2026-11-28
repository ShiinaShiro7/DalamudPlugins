using System;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.Gui.ContextMenu;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace ShiroAutoTreasureMaps.Core.Cleanup;

internal sealed class CleanupContextMenu : IDisposable
{
	private const char MenuPrefix = 'A';

	public CleanupContextMenu()
	{
		Svc.ContextMenu.OnMenuOpened += OnMenuOpened;
	}

	public void Dispose()
	{
		Svc.ContextMenu.OnMenuOpened -= OnMenuOpened;
	}

	private static void OnMenuOpened(IMenuOpenedArgs args)
	{
		if (!Plugin.Instance.Configuration.AutoDiscard)
		{
			return;
		}
		uint itemId = MenuItemId(args);
		if (itemId != 0 && !LootCleanup.IsAlwaysKept(itemId) && !LootCleanup.KeepsRare(itemId))
		{
			bool listed = LootCleanup.OnWhitelist(itemId);
			args.AddMenuItem(new MenuItem
			{
				Name = Loc.T(listed ? L.Cleanup.MenuRemove : L.Cleanup.MenuAdd),
				PrefixChar = 'A',
				OnClicked = (IMenuItemClickedArgs _) =>
				{
					Toggle(itemId, listed);
				}
			});
		}
	}

	private static uint MenuItemId(IMenuOpenedArgs args)
	{
		if (args.MenuType == ContextMenuType.Inventory)
		{
			if (!(args.Target is MenuTargetInventory { TargetItem: { } targetItem }))
			{
				return 0u;
			}
			return targetItem.BaseItemId;
		}
		if (!(args.AddonName == "ChatLog"))
		{
			return 0u;
		}
		return ChatLinkItemId();
	}

	private unsafe static uint ChatLinkItemId()
	{
		AgentChatLog* ptr = AgentChatLog.Instance();
		if (ptr == null || (&ptr->ContextItemId)[2] != 3)
		{
			return 0u;
		}
		uint contextItemId = ptr->ContextItemId;
		if (contextItemId >= 1000000)
		{
			if (contextItemId >= 2000000)
			{
				return contextItemId;
			}
			return contextItemId - 1000000;
		}
		if (contextItemId >= 500000)
		{
			return contextItemId - 500000;
		}
		return contextItemId;
	}

	private static void Toggle(uint itemId, bool listed)
	{
		string arg = NotableLoot.Name(itemId);
		if (listed)
		{
			LootCleanup.RemoveFromWhitelist(itemId);
			Svc.Chat.Print("[ATM] " + Loc.T(L.Cleanup.ChatUnkept, arg));
		}
		else
		{
			LootCleanup.AddToWhitelist(itemId);
			Svc.Chat.Print("[ATM] " + Loc.T(L.Cleanup.ChatKept, arg));
		}
	}
}
