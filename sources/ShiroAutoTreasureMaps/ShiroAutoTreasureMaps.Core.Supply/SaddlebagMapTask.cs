using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class SaddlebagMapTask : MapSupplyTask
{
	private const string Scope = "supply-saddlebag";

	private const int WindowWaitMs = 5000;

	private const int MenuWaitMs = 4000;

	private const int ArrivalWaitMs = 5000;

	private const int ClickPollFrames = 1;

	private bool menuRequested;

	protected override async Task<MapSupplyAnswer> Supply()
	{
		Status = "Opening the saddlebag";
		await FreeForDecipher("supply-saddlebag");
		if (CancelToken.IsCancellationRequested)
		{
			return MapSupplyAnswer.Cancelled;
		}
		bool openedHere = !SaddlebagOps.IsOpen();
		try
		{
			return await TakeOut(Plugin.Instance, openedHere);
		}
		finally
		{
			if (menuRequested)
			{
				SaddlebagOps.CloseMenuNow();
			}
			if (openedHere)
			{
				SaddlebagOps.CloseNow();
			}
		}
	}

	private async Task<MapSupplyAnswer> TakeOut(Plugin plugin, bool openedHere)
	{
		TreasureCatalog catalog = plugin.Catalog;
		if (openedHere)
		{
			Diag("Supply: opening the saddlebag to look for a map.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
			if (!(await WaitUntilTimed(SaddlebagOps.OpenAndShown, 5000, "saddlebag window", 1)))
			{
				return GiveUp(null, L.Maps.SaddlebagReasonNotOpened, $"the saddlebag window did not open within {5000} ms");
			}
		}
		if (!(await WaitUntilTimed(() => SaddlebagMaps.Loaded(catalog), 5000, "saddlebag contents")))
		{
			return GiveUp(null, L.Maps.SaddlebagReasonNotOpened, "the saddlebag window opened, but what it holds never loaded");
		}
		if (!SaddlebagMaps.TryPickNext(catalog, plugin.Configuration, out var pick))
		{
			Diag($"Supply: the saddlebag holds no enabled map that is missing from the bags ({SaddlebagMaps.Read(catalog).Length} tier(s) in it).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
			return MapSupplyAnswer.Empty(L.Maps.SaddlebagReasonNone);
		}
		TreasureTier tier = pick.Tier;
		if (!InventoryOps.HasFreeBagSlot())
		{
			Diag("Supply: " + tier.Name + " is in the saddlebag, but the bags are full.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
			return MapSupplyAnswer.Empty(L.Maps.SaddlebagReasonBagsFull);
		}
		Status = "Taking " + tier.Name + " out of the saddlebag";
		Diag($"Supply: taking {tier.Name} (item {tier.TimewornItemId}) out of the saddlebag from {pick.Container} slot {pick.Slot} ({pick.Count} in the saddlebag).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
		Svc.Chat.Print("[ATM] " + Loc.T(L.Maps.SaddlebagChatTaking, tier.Name));
		menuRequested = true;
		if (!(await WaitUntilTimed(() => SaddlebagOps.ItemMenuShown(pick.Container, pick.Slot), 4000, "saddlebag item menu", 1)))
		{
			return GiveUp(tier.Name, L.Maps.SaddlebagReasonNoEntry, $"the item menu of {pick.Container} slot {pick.Slot} did not open");
		}
		string[] array = SaddlebagOps.MenuEntries();
		int entry = SaddlebagOps.FindRemoveAll(array);
		if (entry == -1)
		{
			return GiveUp(tier.Name, L.Maps.SaddlebagReasonNoEntry, "no Remove All from Saddlebag entry among [" + string.Join(" | ", array) + "]");
		}
		if (!(await WaitUntilTimed(() => SaddlebagOps.ChooseRemoveAll(entry), 4000, "saddlebag remove all", 1)))
		{
			return GiveUp(tier.Name, L.Maps.SaddlebagReasonNoEntry, $"menu entry {entry} could not be chosen");
		}
		if (!(await WaitUntilTimed(() => MapBag.TryFind(catalog, tier.Rank, out var _), 5000, "saddlebag map in the bags")))
		{
			return GiveUp(tier.Name, L.Maps.SaddlebagReasonNotMoved, $"{tier.Name} was not in the bags {5000} ms after the move");
		}
		Diag("Supply: " + tier.Name + " is in the bags now; the bag step deciphers it next.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
		return MapSupplyAnswer.Supplied;
	}

	private MapSupplyAnswer GiveUp(string? mapName, LocString reason, string detail)
	{
		if (CancelToken.IsCancellationRequested)
		{
			return MapSupplyAnswer.Cancelled;
		}
		Warn("Supply: giving up on the saddlebag for this run: " + detail + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\SaddlebagMapTask.cs");
		Plugin.Instance.Controller.SessionSnapshot?.NoteSaddlebagGaveUp();
		string text = ((mapName == null) ? Loc.T(reason) : Loc.T(L.Maps.SaddlebagChatFailed, mapName, Loc.T(reason)));
		Svc.Chat.PrintError("[ATM] " + text);
		return MapSupplyAnswer.Empty(reason);
	}
}
