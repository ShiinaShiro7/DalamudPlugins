using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Statuses;
using ECommons.DalamudServices;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class FoodOps
{
	public const uint WellFedStatusId = 48u;

	public const uint MedicatedStatusId = 49u;

	private const uint UseFromAnySlot = 65535u;

	private const string UseThrottleKey = "ShiroAutoTreasureMaps.Food.Use";

	private const int UseThrottleMs = 500;

	private static readonly uint[] ConsumableUiCategories = new uint[3] { 44u, 45u, 46u };

	private static readonly InventoryType[] Bags = new InventoryType[4]
	{
		InventoryType.Inventory1,
		InventoryType.Inventory2,
		InventoryType.Inventory3,
		InventoryType.Inventory4
	};

	private static readonly HashSet<uint> ownedItemIds = new HashSet<uint>();

	private static ConsumableEntry[]? catalog;

	private static ConsumableEntry[] Catalog => catalog ?? (catalog = BuildCatalog());

	public static float MinimumBuffSeconds(Configuration configuration)
	{
		return Math.Max(0, configuration.AutoConsumeMinMinutes) * 60;
	}

	public static bool HasStatus(uint statusId, float minimumSeconds)
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		StatusList statusList = localPlayer.StatusList;
		for (int i = 0; i < statusList.Length; i++)
		{
			IStatus status = statusList[i];
			if (status != null && status.StatusId == statusId && (minimumSeconds <= 0f || status.RemainingTime > minimumSeconds))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsAvailable(ConsumableEntry entry)
	{
		if (!entry.CanBeHq || ItemCount(entry.ItemId, highQuality: true) <= 0)
		{
			return ItemCount(entry.ItemId, highQuality: false) > 0;
		}
		return true;
	}

	public static bool AnyNeeded(Configuration configuration)
	{
		float minimumSeconds = MinimumBuffSeconds(configuration);
		List<ConsumableEntry> autoConsumeItems = configuration.AutoConsumeItems;
		for (int i = 0; i < autoConsumeItems.Count; i++)
		{
			ConsumableEntry consumableEntry = autoConsumeItems[i];
			if (!HasStatus(consumableEntry.StatusId, minimumSeconds) && IsAvailable(consumableEntry))
			{
				return true;
			}
		}
		return false;
	}

	public unsafe static bool UseConsumable(ConsumableEntry entry)
	{
		if (!EzThrottler.Throttle("ShiroAutoTreasureMaps.Food.Use"))
		{
			return false;
		}
		ActionManager* ptr = ActionManager.Instance();
		if (ptr == null)
		{
			return false;
		}
		bool flag = entry.CanBeHq && ItemCount(entry.ItemId, highQuality: true) > 0;
		if (!flag && ItemCount(entry.ItemId, highQuality: false) == 0)
		{
			return false;
		}
		uint actionId = (flag ? (entry.ItemId + 1000000) : entry.ItemId);
		ptr->UseAction(ActionType.Item, actionId, 3758096384uL, 65535u, ActionManager.UseActionMode.None, 0u, null);
		return true;
	}

	public static void FillAvailable(List<ConsumableEntry> destination)
	{
		destination.Clear();
		CollectOwnedItemIds();
		ConsumableEntry[] array = Catalog;
		for (int i = 0; i < array.Length; i++)
		{
			if (ownedItemIds.Contains(array[i].ItemId))
			{
				destination.Add(array[i]);
			}
		}
	}

	private unsafe static int ItemCount(uint itemId, bool highQuality)
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr != null)
		{
			return ptr->GetInventoryItemCount(itemId, highQuality, checkEquipped: true, checkArmory: true, 0);
		}
		return 0;
	}

	private unsafe static void CollectOwnedItemIds()
	{
		ownedItemIds.Clear();
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return;
		}
		for (int i = 0; i < Bags.Length; i++)
		{
			InventoryContainer* inventoryContainer = ptr->GetInventoryContainer(Bags[i]);
			if (inventoryContainer == null || !inventoryContainer->IsLoaded)
			{
				continue;
			}
			for (int j = 0; j < inventoryContainer->Size; j++)
			{
				InventoryItem* inventorySlot = inventoryContainer->GetInventorySlot(j);
				if (inventorySlot != null && inventorySlot->ItemId != 0)
				{
					ownedItemIds.Add(inventorySlot->ItemId);
				}
			}
		}
	}

	private static ConsumableEntry[] BuildCatalog()
	{
		ExcelSheet<Item> excelSheet = Svc.Data.GetExcelSheet<Item>();
		List<ConsumableEntry> list = new List<ConsumableEntry>();
		for (int i = 0; i < excelSheet.Count; i++)
		{
			Item rowAt = excelSheet.GetRowAt(i);
			if (Array.IndexOf(ConsumableUiCategories, rowAt.ItemUICategory.RowId) < 0)
			{
				continue;
			}
			ItemAction? valueNullable = rowAt.ItemAction.ValueNullable;
			if (!valueNullable.HasValue)
			{
				continue;
			}
			uint num = valueNullable.GetValueOrDefault().Data[0];
			if (num - 48 <= 1)
			{
				string text = rowAt.Name.ExtractText();
				if (!string.IsNullOrWhiteSpace(text))
				{
					list.Add(new ConsumableEntry
					{
						ItemId = rowAt.RowId,
						Name = GameGlyphs.Cover(text),
						StatusId = num,
						CanBeHq = rowAt.CanBeHq
					});
				}
			}
		}
		ConsumableEntry[] array = list.ToArray();
		Array.Sort(array, (ConsumableEntry left, ConsumableEntry right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
		return array;
	}
}
