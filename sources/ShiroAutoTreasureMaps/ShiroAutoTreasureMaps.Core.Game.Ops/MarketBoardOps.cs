using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using ShiroAutoTreasureMaps.Core.Market;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class MarketBoardOps
{
	public const int MaxListings = 100;

	private const string SearchAddon = "ItemSearch";

	private const string ResultAddon = "ItemSearchResult";

	public static bool Supported()
	{
		if (InfoProxyItemSearch.Addresses.ProcessRequestResult.Value != 0 && InfoProxyItemSearch.Addresses.ProcessPurchaseResponse.Value != 0 && InfoProxyItemSearch.Addresses.SetLastPurchasedItem.Value != 0)
		{
			return InfoProxyItemSearch.Addresses.SendPurchaseRequestPacket.Value != 0;
		}
		return false;
	}

	public static IGameObject? FindNearestBoard()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		IObjectTable objects = Svc.Objects;
		Span<uint> span = MarketBoards.ObjectIds.AsSpan();
		IGameObject result = null;
		float num = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && ((ReadOnlySpan<uint>)span).Contains(gameObject.BaseId))
			{
				float num2 = Vector3.DistanceSquared(localPlayer.Position, gameObject.Position);
				if (!(num2 >= num))
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static bool SearchOpen()
	{
		return NpcInteraction.IsAddonReady("ItemSearch");
	}

	public static bool CloseNextWindow()
	{
		if (NpcInteraction.IsAddonReady("ItemSearchResult"))
		{
			NpcInteraction.Close("ItemSearchResult");
			return true;
		}
		if (NpcInteraction.IsAddonReady("ItemSearch"))
		{
			NpcInteraction.Close("ItemSearch");
			return true;
		}
		return false;
	}

	public static void CloseAll()
	{
		CloseNow("ItemSearchResult");
		CloseNow("ItemSearch");
	}

	public unsafe static uint Gil()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr != null)
		{
			return ptr->GetGil();
		}
		return 0u;
	}

	public unsafe static int EmptyBagSlots()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr != null)
		{
			return (int)ptr->GetEmptySlotsInBag();
		}
		return 0;
	}

	public unsafe static uint SearchedItem()
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		if (ptr != null)
		{
			return ptr->SearchItemId;
		}
		return 0u;
	}

	public unsafe static bool RequestListings(uint itemId)
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		if (ptr == null)
		{
			return false;
		}
		ptr->EntryCount = 0u;
		ptr->SearchItemId = itemId;
		return ptr->RequestData();
	}

	public unsafe static bool ListingsComplete(uint itemId, int promised)
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		if (ptr == null || ptr->SearchItemId != itemId)
		{
			return false;
		}
		int num = Math.Min(promised, 100);
		if (ptr->EntryCount < num)
		{
			return false;
		}
		Span<MarketBoardListing> listings = ptr->Listings;
		for (int i = 0; i < num; i++)
		{
			ref MarketBoardListing reference = ref listings[i];
			if (reference.ItemId != itemId || reference.ListingId == 0L || reference.UnitPrice == 0)
			{
				return false;
			}
		}
		return true;
	}

	public unsafe static int ReadListings(uint itemId, int promised, Span<MarketListing> into)
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		if (ptr == null)
		{
			return 0;
		}
		int num = Math.Min(Math.Min(promised, 100), into.Length);
		Span<MarketBoardListing> listings = ptr->Listings;
		int result = 0;
		for (int i = 0; i < num; i++)
		{
			ref MarketBoardListing reference = ref listings[i];
			if (reference.ItemId == itemId && reference.ListingId != 0L)
			{
				into[result++] = new MarketListing(reference.ListingId, reference.RetainerId, reference.UnitPrice, reference.TotalTax, reference.Quantity);
			}
		}
		return result;
	}

	public unsafe static bool StillListed(in MarketListing listing, uint itemId)
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		MarketBoardListing* found;
		if (ptr != null)
		{
			return TryFindRow(ptr, in listing, itemId, out found);
		}
		return false;
	}

	public unsafe static bool Purchase(in MarketListing listing, uint itemId)
	{
		InfoProxyItemSearch* ptr = InfoProxyItemSearch.Instance();
		if (ptr == null || !TryFindRow(ptr, in listing, itemId, out var found))
		{
			return false;
		}
		if (ptr->SetLastPurchasedItem(found))
		{
			return ptr->SendPurchaseRequestPacket();
		}
		return false;
	}

	public unsafe static bool IsOwnRetainer(ulong retainerId)
	{
		if (retainerId == 0L)
		{
			return false;
		}
		RetainerManager* ptr = RetainerManager.Instance();
		if (ptr != null)
		{
			Span<RetainerManager.Retainer> retainers = ptr->Retainers;
			for (int i = 0; i < retainers.Length; i++)
			{
				if (retainers[i].RetainerId == retainerId)
				{
					return true;
				}
			}
		}
		InfoProxyItemSearch* ptr2 = InfoProxyItemSearch.Instance();
		if (ptr2 == null)
		{
			return false;
		}
		Span<PlayerRetainerInfo> playerRetainers = ptr2->PlayerRetainers;
		int num = Math.Min((int)ptr2->PlayerRetainerCount, playerRetainers.Length);
		for (int j = 0; j < num; j++)
		{
			if (playerRetainers[j].RetainerId == retainerId)
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static bool TryFindRow(InfoProxyItemSearch* proxy, in MarketListing listing, uint itemId, out MarketBoardListing* found)
	{
		found = null;
		Span<MarketBoardListing> listings = proxy->Listings;
		int num = (int)Math.Min(proxy->EntryCount, 100u);
		for (int i = 0; i < num; i++)
		{
			ref MarketBoardListing reference = ref listings[i];
			if (reference.ListingId == listing.ListingId)
			{
				if (reference.ItemId != itemId || reference.RetainerId != listing.RetainerId || reference.UnitPrice != listing.UnitPrice || reference.TotalTax != listing.TotalTax || reference.Quantity != listing.Quantity)
				{
					return false;
				}
				found = (MarketBoardListing*)Unsafe.AsPointer(in reference);
				return true;
			}
		}
		return false;
	}

	private unsafe static void CloseNow(string addonName)
	{
		if (GenericHelpers.TryGetAddonByName<AtkUnitBase>(addonName, out var AddonPtr) && AddonPtr->IsVisible)
		{
			AddonPtr->Close(fireCallback: true);
		}
	}
}
