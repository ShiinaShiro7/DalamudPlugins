using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Gather;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.Automation;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class GatherOps
{
	public const int NoSlot = -1;

	private const string GatheringAddon = "Gathering";

	private const int SlotCount = 8;

	private const int CloseValue = -1;

	private const uint FirstCrystalItemId = 2u;

	private const uint LastCrystalItemId = 19u;

	private const int FirstSlotValue = 5;

	private const int ValuesPerSlot = 11;

	private const int SlotFlagsOffset = 5;

	private const uint NeedsPerceptionFlag = 1u;

	private const int CollectableOffset = 10;

	private const uint CollectableValue = 2u;

	public static IGameObject? FindLiveNode(in MapGatherArea area, List<GatherNodeKey> standing)
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		IObjectTable objects = Svc.Objects;
		IGameObject result = null;
		float num = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.ObjectKind == ObjectKind.GatheringPoint && gameObject.IsTargetable && MapGatherTable.Contains(area.PointIds, gameObject.BaseId) && !IsStanding(standing, gameObject))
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

	public static IGameObject? FindById(ulong gameObjectId)
	{
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.GameObjectId == gameObjectId && gameObject.IsTargetable)
			{
				return gameObject;
			}
		}
		return null;
	}

	public static GatherNodeKey KeyOf(IGameObject node)
	{
		return new GatherNodeKey(node.BaseId, node.Position);
	}

	public unsafe static bool WindowOpen()
	{
		AddonGathering* addon;
		return TryGetWindow(out addon);
	}

	public static bool Gathering()
	{
		return Svc.Condition[ConditionFlag.Gathering];
	}

	public static bool ActionUnderWay()
	{
		return Svc.Condition[ConditionFlag.ExecutingGatheringAction];
	}

	public unsafe static bool HasItems()
	{
		if (!TryGetWindow(out var addon))
		{
			return false;
		}
		Span<uint> itemIds = addon->ItemIds;
		for (int i = 0; i < 8; i++)
		{
			if (itemIds[i] != 0)
			{
				return true;
			}
		}
		return false;
	}

	public unsafe static uint ItemAt(int slot)
	{
		if (slot < 0 || slot >= 8 || !TryGetWindow(out var addon))
		{
			return 0u;
		}
		return addon->ItemIds[slot];
	}

	public unsafe static int FindSlot(ImmutableArray<uint> mapItemIds, out uint itemId)
	{
		itemId = 0u;
		if (!TryGetWindow(out var addon))
		{
			return -1;
		}
		Span<uint> itemIds = addon->ItemIds;
		for (int i = 0; i < 8; i++)
		{
			if (itemIds[i] != 0 && MapGatherTable.Contains(mapItemIds, itemIds[i]))
			{
				itemId = itemIds[i];
				return i;
			}
		}
		return -1;
	}

	public unsafe static int PickFillerSlot(ImmutableArray<uint> mapItemIds, int refusedSlots, bool bagItemsAllowed)
	{
		if (!TryGetWindow(out var addon))
		{
			return -1;
		}
		Span<uint> itemIds = addon->ItemIds;
		int num = -1;
		for (int i = 0; i < 8; i++)
		{
			uint num2 = itemIds[i];
			if (num2 != 0 && (refusedSlots & (1 << i)) == 0 && !MapGatherTable.Contains(mapItemIds, num2) && !NeedsPerception(addon, i) && !IsCollectable(addon, i))
			{
				if (num2 >= 2 && num2 <= 19)
				{
					return i;
				}
				if (bagItemsAllowed && num == -1)
				{
					num = i;
				}
			}
		}
		return num;
	}

	public unsafe static bool GatherSlot(int slot)
	{
		if (slot < 0 || slot >= 8 || !TryGetWindow(out var addon))
		{
			return false;
		}
		RunLog.Debug($"Gathering: gathering slot {slot} (item {addon->ItemIds[slot]})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\GatherOps.cs");
		Callback.Fire(&addon->AtkUnitBase, true, slot, 0);
		return true;
	}

	public unsafe static bool Close()
	{
		if (!TryGetWindow(out var addon))
		{
			return false;
		}
		Callback.Fire(&addon->AtkUnitBase, true, -1);
		return true;
	}

	public static bool HasFreeBagSlot()
	{
		return FreeBagSlots() != 0;
	}

	public unsafe static uint FreeBagSlots()
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr != null)
		{
			return ptr->GetEmptySlotsInBag();
		}
		return 0u;
	}

	private static bool IsStanding(List<GatherNodeKey> standing, IGameObject candidate)
	{
		uint baseId = candidate.BaseId;
		Vector3 position = candidate.Position;
		for (int i = 0; i < standing.Count; i++)
		{
			if (standing[i].BaseId == baseId && standing[i].Position == position)
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static bool NeedsPerception(AddonGathering* addon, int slot)
	{
		return (SlotValue(addon, slot, 5) & 1) != 0;
	}

	private unsafe static bool IsCollectable(AddonGathering* addon, int slot)
	{
		return SlotValue(addon, slot, 10) == 2;
	}

	private unsafe static uint SlotValue(AddonGathering* addon, int slot, int offset)
	{
		int num = 5 + 11 * slot + offset;
		AtkUnitBase* ptr = &addon->AtkUnitBase;
		if (ptr->AtkValues != null && num < ptr->AtkValuesCount)
		{
			return ptr->AtkValues[num].UInt;
		}
		return 0u;
	}

	private unsafe static bool TryGetWindow(out AddonGathering* addon)
	{
		if (GenericHelpers.TryGetAddonByName<AddonGathering>("Gathering", out addon) && addon != null)
		{
			return GenericHelpers.IsAddonReady(&addon->AtkUnitBase);
		}
		return false;
	}
}
