using System;
using System.Collections.Generic;
using System.Globalization;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Cleanup;

internal static class LootCleanup
{
	private const int DiscardDelayMinMs = 700;

	private const int DiscardDelayMaxMs = 1400;

	private const int BusyRetryMs = 500;

	private const int MaxAttemptsPerSlot = 3;

	private const int MaxDiscardsPerPass = 60;

	private const byte NotableRarity = 1;

	private const uint MedicineCategory = 44u;

	private const uint MealCategory = 46u;

	private const uint FurnishingCategory = 57u;

	private const uint FirstHousingCategory = 65u;

	private const uint LastHousingCategory = 80u;

	private const uint MinionCategory = 81u;

	private const uint CardCategory = 86u;

	private const uint OrchestrionCategory = 94u;

	private const uint PaintingCategory = 95u;

	private static readonly InventoryType[] Bags = new InventoryType[4]
	{
		InventoryType.Inventory1,
		InventoryType.Inventory2,
		InventoryType.Inventory3,
		InventoryType.Inventory4
	};

	private static readonly List<PendingLoot> pending = new List<PendingLoot>();

	private static readonly List<PendingLoot> preview = new List<PendingLoot>();

	private static readonly Dictionary<uint, int> discardedTotals = new Dictionary<uint, int>();

	private static bool running;

	private static ulong ownerContentId;

	private static long nextActionAtMs;

	private static int discardedThisPass;

	private static InventoryType lastContainer;

	private static ushort lastSlot;

	private static uint lastItemId;

	private static bool lastHighQuality;

	private static int lastAttempts;

	private static int lastQuantity;

	public static int Revision { get; private set; }

	public static IReadOnlyList<PendingLoot> Pending => pending;

	public static bool HasPending => pending.Count > 0;

	public static bool Running => running;

	public static IReadOnlyList<PendingLoot> Preview => preview;

	public static bool HasShown
	{
		get
		{
			if (pending.Count <= 0)
			{
				return preview.Count > 0;
			}
			return true;
		}
	}

	public static Dictionary<uint, int> CaptureDiscards()
	{
		return new Dictionary<uint, int>(discardedTotals);
	}

	public static Dictionary<uint, int> BagsWithoutDiscardsSince(Dictionary<uint, int> discardsBefore, Dictionary<uint, int> bags)
	{
		Dictionary<uint, int> adjusted = new Dictionary<uint, int>(bags);
		foreach (var (key, total) in discardedTotals)
		{
			int discarded = total - discardsBefore.GetValueOrDefault(key);
			if (discarded > 0)
			{
				adjusted[key] = adjusted.GetValueOrDefault(key) + discarded;
			}
		}
		return adjusted;
	}

	public static void Note(Dictionary<uint, int> bagsBefore, Dictionary<uint, int> bagsAfter = null)
	{
		DropPreview();
		if (!Plugin.Instance.Configuration.AutoDiscard || bagsBefore == null)
		{
			return;
		}
		ulong contentId = Svc.PlayerState.ContentId;
		if (pending.Count > 0 && ownerContentId != contentId)
		{
			RunLog.Info("Cleanup: the noted loot was another character's; it is forgotten.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
			pending.Clear();
			Revision++;
		}
		ownerContentId = contentId;
		int autoDiscardMaxQuantity = Plugin.Instance.Configuration.AutoDiscardMaxQuantity;
		foreach (var item3 in BagSnapshot.KeyedGains(bagsBefore, bagsAfter ?? BagSnapshot.Capture()))
		{
			uint item = item3.Key;
			int item2 = item3.Gained;
			PendingLoot gain = new PendingLoot(BagSnapshot.ItemIdOf(item), item2, BagSnapshot.IsHighQualityKey(item));
			if (!Listable(in gain, bagsBefore, log: true))
			{
				continue;
			}
			int num = IndexOf(gain.ItemId, gain.HighQuality);
			int num2 = ((num >= 0) ? pending[num].Quantity : 0) + gain.Quantity;
			if (OverLimit(num2, autoDiscardMaxQuantity))
			{
				RunLog.Debug($"Cleanup: keeping item {Describe(gain.ItemId, gain.HighQuality)}; {num2} looted is over the limit of {autoDiscardMaxQuantity}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
				if (num >= 0)
				{
					pending.RemoveAt(num);
					Revision++;
				}
			}
			else
			{
				if (num < 0)
				{
					pending.Add(gain with
					{
						Quantity = num2
					});
				}
				else
				{
					pending[num] = gain with
					{
						Quantity = num2
					};
				}
				Revision++;
			}
		}
	}

	public static void ShowPreview(Dictionary<uint, int> bagsBefore)
	{
		preview.Clear();
		if (Plugin.Instance.Configuration.AutoDiscard)
		{
			int autoDiscardMaxQuantity = Plugin.Instance.Configuration.AutoDiscardMaxQuantity;
			foreach (var item3 in BagSnapshot.KeyedGains(bagsBefore, BagSnapshot.Capture()))
			{
				uint item = item3.Key;
				int item2 = item3.Gained;
				PendingLoot gain = new PendingLoot(BagSnapshot.ItemIdOf(item), item2, BagSnapshot.IsHighQualityKey(item));
				int num = IndexOf(gain.ItemId, gain.HighQuality);
				if (Listable(in gain, bagsBefore, log: false) && !OverLimit(((num >= 0) ? pending[num].Quantity : 0) + gain.Quantity, autoDiscardMaxQuantity))
				{
					preview.Add(gain);
				}
			}
		}
		Revision++;
	}

	public static void DropPreview()
	{
		if (preview.Count != 0)
		{
			preview.Clear();
			Revision++;
		}
	}

	public static void ApplyLimit()
	{
		int limit = Plugin.Instance.Configuration.AutoDiscardMaxQuantity;
		if (pending.RemoveAll((PendingLoot item) => OverLimit(item.Quantity, limit)) + preview.RemoveAll((PendingLoot item) => OverLimit(item.Quantity, limit)) > 0)
		{
			Revision++;
		}
	}

	private static bool Listable(in PendingLoot gain, Dictionary<uint, int> bagsBefore, bool log)
	{
		if (gain.Quantity <= 0 || IsKept(gain.ItemId) || CountInBags(gain.ItemId, gain.HighQuality) == 0)
		{
			return false;
		}
		int valueOrDefault = bagsBefore.GetValueOrDefault(BagSnapshot.Key(gain.ItemId, gain.HighQuality));
		if (IndexOf(gain.ItemId, gain.HighQuality) < 0 && valueOrDefault > 0 && !Unstacked(gain.ItemId))
		{
			if (log)
			{
				RunLog.Debug($"Cleanup: not listing item {Describe(gain.ItemId, gain.HighQuality)}; the bags held {valueOrDefault} before the coffer", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
			}
			return false;
		}
		return true;
	}

	private static bool Unstacked(uint itemId)
	{
		Item? rowOrDefault = Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId);
		if (rowOrDefault.HasValue)
		{
			Item valueOrDefault = rowOrDefault.GetValueOrDefault();
			if (valueOrDefault.StackSize <= 1)
			{
				return valueOrDefault.EquipSlotCategory.RowId == 0;
			}
		}
		return false;
	}

	private static bool OverLimit(int quantity, int limit)
	{
		if (limit > 0)
		{
			return quantity > limit;
		}
		return false;
	}

	public static bool IsKept(uint itemId)
	{
		if (!IsAlwaysKept(itemId) && !KeepsRare(itemId) && !KeptAsNotable(itemId))
		{
			return OnWhitelist(itemId);
		}
		return true;
	}

	public static bool IsAlwaysKept(uint itemId)
	{
		if (!Plugin.Instance.Catalog.TryGetByTimewornItem(itemId, out var _))
		{
			return Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId)?.IsIndisposable ?? true;
		}
		return true;
	}

	private static bool KeptAsNotable(uint itemId)
	{
		if (Plugin.Instance.Configuration.AutoDiscardKeepNotable && !RareLoot.IsRare(itemId))
		{
			Item? rowOrDefault = Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId);
			if (rowOrDefault.HasValue)
			{
				return KeptByKind(rowOrDefault.GetValueOrDefault());
			}
		}
		return false;
	}

	private static bool KeptByKind(in Item item)
	{
		bool flag = item.Rarity > 1 || item.IsUnique || item.EquipSlotCategory.RowId != 0 || KeptCategory(item.ItemUICategory.RowId);
		if (!flag)
		{
			bool flag2 = item.ItemAction.RowId != 0;
			if (flag2)
			{
				uint rowId = item.ItemUICategory.RowId;
				bool flag3 = ((rowId == 44 || rowId == 46) ? true : false);
				flag2 = !flag3;
			}
			flag = flag2;
		}
		return flag;
	}

	private static bool KeptCategory(uint category)
	{
		switch (category)
		{
		case 57u:
		case 65u:
		case 66u:
		case 67u:
		case 68u:
		case 69u:
		case 70u:
		case 71u:
		case 72u:
		case 73u:
		case 74u:
		case 75u:
		case 76u:
		case 77u:
		case 78u:
		case 79u:
		case 80u:
		case 81u:
		case 86u:
		case 94u:
		case 95u:
			return true;
		default:
			return false;
		}
	}

	public static bool OnWhitelist(uint itemId)
	{
		return Plugin.Instance.Configuration.AutoDiscardKeep.Contains(itemId);
	}

	public static bool KeepsRare(uint itemId)
	{
		if (RareLoot.IsRare(itemId))
		{
			return !Plugin.Instance.Configuration.AutoDiscardRare.Contains(itemId);
		}
		return false;
	}

	public static void SetRareKept(uint itemId, bool keep)
	{
		Configuration configuration = Plugin.Instance.Configuration;
		if (!keep)
		{
			if (!configuration.AutoDiscardRare.Contains(itemId))
			{
				configuration.AutoDiscardRare.Add(itemId);
				configuration.SaveDebounced();
			}
		}
		else if (configuration.AutoDiscardRare.Remove(itemId))
		{
			configuration.SaveDebounced();
			Unlist(itemId);
		}
	}

	public static void AddToWhitelist(uint itemId)
	{
		Configuration configuration = Plugin.Instance.Configuration;
		if (!configuration.AutoDiscardKeep.Contains(itemId))
		{
			configuration.AutoDiscardKeep.Add(itemId);
			configuration.SaveDebounced();
			Unlist(itemId);
		}
	}

	private static void Unlist(uint itemId)
	{
		if (pending.RemoveAll((PendingLoot item) => item.ItemId == itemId) > 0)
		{
			Revision++;
		}
		if (preview.RemoveAll((PendingLoot item) => item.ItemId == itemId) > 0)
		{
			Revision++;
		}
	}

	public static void RemoveFromWhitelist(uint itemId)
	{
		Configuration configuration = Plugin.Instance.Configuration;
		if (configuration.AutoDiscardKeep.Remove(itemId))
		{
			configuration.SaveDebounced();
		}
	}

	public static void Start()
	{
		if (!running && pending.Count != 0 && Plugin.Instance.Configuration.AutoDiscard)
		{
			if (ownerContentId != Svc.PlayerState.ContentId)
			{
				RunLog.Info("Cleanup: the noted loot was another character's; it is forgotten and nothing is discarded.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
				Clear();
				return;
			}
			ConsumeLastSlotIfGone();
			running = true;
			discardedThisPass = 0;
			lastItemId = 0u;
			lastQuantity = 0;
			nextActionAtMs = 0L;
			RunLog.Debug($"Cleanup: discarding {pending.Count} kinds of loot", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
		}
	}

	public static void Clear()
	{
		Stop();
		DropPreview();
		if (pending.Count != 0)
		{
			pending.Clear();
			Revision++;
		}
	}

	public static void Stop()
	{
		if (running)
		{
			ConsumeLastSlotIfGone();
			running = false;
			RunLog.Debug($"Cleanup: stopped after {discardedThisPass} discards", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
		}
	}

	public unsafe static void Tick()
	{
		if (!running)
		{
			return;
		}
		if (!Plugin.Instance.Configuration.AutoDiscard || ownerContentId != Svc.PlayerState.ContentId)
		{
			Clear();
			return;
		}
		long tickCount = Environment.TickCount64;
		ConsumeLastSlotIfGone();
		if (tickCount < nextActionAtMs)
		{
			return;
		}
		if (!CharacterFree())
		{
			nextActionAtMs = tickCount + 500;
			return;
		}
		bool flag = TryFindNextSlot(out var container, out var slot, out var itemId, out var highQuality);
		if (!flag || container != lastContainer || slot != lastSlot || itemId != lastItemId || highQuality != lastHighQuality)
		{
			ConsumeLastSlot();
		}
		if (!flag)
		{
			Finish();
		}
		else
		{
			if (!AllLoot(itemId, highQuality))
			{
				return;
			}
			if (container == lastContainer && slot == lastSlot && itemId == lastItemId && highQuality == lastHighQuality)
			{
				if (++lastAttempts > 3)
				{
					GiveUp(itemId, highQuality);
					return;
				}
			}
			else
			{
				if (discardedThisPass >= 60)
				{
					running = false;
					RunLog.Warning($"Cleanup: stopped at the cap of {60} discards; the rest waits for the next pass", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
					Svc.Chat.Print("[ATM] " + Loc.T(L.Cleanup.ChatCapped, 60));
					return;
				}
				lastContainer = container;
				lastSlot = slot;
				lastItemId = itemId;
				lastHighQuality = highQuality;
				lastAttempts = 1;
				lastQuantity = SlotQuantity(container, slot);
				discardedThisPass++;
			}
			InventoryManager* ptr = InventoryManager.Instance();
			int value = ((ptr == null) ? (-1) : ptr->DiscardItem(container, slot));
			RunLog.Info($"Cleanup: discarding {NotableLoot.Name(itemId)} x{lastQuantity} (item {Describe(itemId, highQuality)}) from {container} slot {slot}, attempt {lastAttempts}, result {value}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
			nextActionAtMs = tickCount + Random.Shared.Next(700, 1401);
		}
	}

	private static void ConsumeLastSlot()
	{
		if (lastItemId == 0 || lastQuantity <= 0)
		{
			return;
		}
		uint key = BagSnapshot.Key(lastItemId, lastHighQuality);
		discardedTotals[key] = discardedTotals.GetValueOrDefault(key) + lastQuantity;
		int num = IndexOf(lastItemId, lastHighQuality);
		if (num >= 0)
		{
			int num2 = pending[num].Quantity - lastQuantity;
			if (num2 > 0)
			{
				pending[num] = pending[num]with
				{
					Quantity = num2
				};
			}
			else
			{
				pending.RemoveAt(num);
			}
			Revision++;
		}
		lastQuantity = 0;
	}

	private static void ConsumeLastSlotIfGone()
	{
		if (lastItemId != 0 && !SlotHolds(lastContainer, lastSlot, lastItemId, lastHighQuality))
		{
			ConsumeLastSlot();
		}
	}

	private unsafe static bool SlotHolds(InventoryType container, ushort slot, uint itemId, bool highQuality)
	{
		InventoryManager* ptr = InventoryManager.Instance();
		InventoryContainer* ptr2 = ((ptr == null) ? null : ptr->GetInventoryContainer(container));
		InventoryItem* ptr3 = ((ptr2 == null) ? null : ptr2->GetInventorySlot(slot));
		if (ptr3 != null && ptr3->ItemId == itemId)
		{
			return ptr3->IsHighQuality() == highQuality;
		}
		return false;
	}

	private unsafe static int SlotQuantity(InventoryType container, ushort slot)
	{
		InventoryManager* ptr = InventoryManager.Instance();
		InventoryContainer* ptr2 = ((ptr == null) ? null : ptr->GetInventoryContainer(container));
		InventoryItem* ptr3 = ((ptr2 == null) ? null : ptr2->GetInventorySlot(slot));
		if (ptr3 != null)
		{
			return ptr3->Quantity;
		}
		return 0;
	}

	private static void Finish()
	{
		running = false;
		int num = discardedThisPass;
		pending.Clear();
		Revision++;
		RunLog.Debug($"Cleanup: done, {num} slots discarded", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
		if (num > 0)
		{
			Svc.Chat.Print("[ATM] " + Loc.Plural(L.Cleanup.ChatDone, num));
		}
	}

	private static void GiveUp(uint itemId, bool highQuality)
	{
		int num = IndexOf(itemId, highQuality);
		if (num >= 0)
		{
			pending.RemoveAt(num);
			Revision++;
		}
		lastItemId = 0u;
		string text = NotableLoot.Name(itemId);
		RunLog.Warning($"Cleanup: item {Describe(itemId, highQuality)} ({text}) stayed in its slot after {3} discards; taken off the list", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
		Svc.Chat.PrintError("[ATM] " + Loc.T(L.Cleanup.ChatGaveUp, text));
	}

	private static bool AllLoot(uint itemId, bool highQuality)
	{
		int num = IndexOf(itemId, highQuality);
		int num2 = ((num >= 0) ? pending[num].Quantity : 0);
		int num3 = CountInBags(itemId, highQuality);
		if (num3 <= num2 || (num >= 0 && Unstacked(itemId)))
		{
			return true;
		}
		if (num >= 0)
		{
			pending.RemoveAt(num);
			Revision++;
		}
		RunLog.Debug($"Cleanup: not discarding item {Describe(itemId, highQuality)}; the bags hold {num3} but only {num2} were looted", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Cleanup\\LootCleanup.cs");
		return false;
	}

	private unsafe static bool TryFindNextSlot(out InventoryType container, out ushort slot, out uint itemId, out bool highQuality)
	{
		container = InventoryType.Inventory1;
		slot = 0;
		itemId = 0u;
		highQuality = false;
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return false;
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
				if (inventorySlot != null && inventorySlot->ItemId != 0 && IndexOf(inventorySlot->ItemId, inventorySlot->IsHighQuality()) >= 0 && !IsKept(inventorySlot->ItemId))
				{
					container = Bags[i];
					slot = (ushort)j;
					itemId = inventorySlot->ItemId;
					highQuality = inventorySlot->IsHighQuality();
					return true;
				}
			}
		}
		return false;
	}

	private unsafe static int CountInBags(uint itemId, bool highQuality)
	{
		InventoryManager* ptr = InventoryManager.Instance();
		if (ptr == null)
		{
			return 0;
		}
		int num = 0;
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
				if (inventorySlot != null && inventorySlot->ItemId == itemId && inventorySlot->IsHighQuality() == highQuality)
				{
					num += inventorySlot->Quantity;
				}
			}
		}
		return num;
	}

	private static bool CharacterFree()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer != null && !localPlayer.IsDead && !Svc.Condition[ConditionFlag.BetweenAreas] && !Svc.Condition[ConditionFlag.BetweenAreas51] && !Svc.Condition[ConditionFlag.Casting] && !Svc.Condition[ConditionFlag.Occupied] && !Svc.Condition[ConditionFlag.OccupiedInEvent])
		{
			return !Svc.Condition[ConditionFlag.OccupiedInQuestEvent];
		}
		return false;
	}

	private static string Describe(uint itemId, bool highQuality)
	{
		if (!highQuality)
		{
			return itemId.ToString(CultureInfo.InvariantCulture);
		}
		return $"{itemId} (HQ)";
	}

	private static int IndexOf(uint itemId, bool highQuality)
	{
		for (int i = 0; i < pending.Count; i++)
		{
			if (pending[i].ItemId == itemId && pending[i].HighQuality == highQuality)
			{
				return i;
			}
		}
		return -1;
	}
}
