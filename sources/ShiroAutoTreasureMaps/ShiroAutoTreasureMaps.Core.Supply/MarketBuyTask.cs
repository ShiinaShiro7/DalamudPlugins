using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Player;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class MarketBuyTask(TreasureSession? session, byte onlyRank) : MapSupplyTask
{
	private enum ListingsRead : byte
	{
		Read,
		Retry,
		Throttled,
		BoardLost,
		Interfered
	}

	private enum Attempt : byte
	{
		Bought,
		OwnRetainer,
		ListingGone,
		UniqueHeld,
		BagFull,
		NotEnoughGil,
		Throttled,
		Stale,
		Unanswered,
		NotLanded,
		Cancelled
	}

	private enum TierStep : byte
	{
		Reread,
		NextTier,
		Done
	}

	private readonly record struct SentPurchase(TreasureTier Tier, MarketListing Listing, uint GilBefore, int HeldBefore, int Sequence);

	private const int AheadReadyWaitMs = 15000;

	private TreasureTier? boughtTier;

	private const string Scope = "market";

	private const float BoardArrivalMeters = 6f;

	private const float NearbyBoardMeters = 15f;

	private const int BoardInteractAttempts = 2;

	private const int BoardReopens = 2;

	private const int RequestAttempts = 3;

	private const int PurchaseAttempts = 3;

	private const int RequestAnswerTimeoutMs = 8000;

	private const int ListingsTimeoutMs = 10000;

	private const int PurchaseAnswerTimeoutMs = 10000;

	private const int PurchaseLandTimeoutMs = 5000;

	private const int UnansweredSettleMs = 3000;

	private const int ThrottleRetryMs = 2000;

	private const int ThrottleRetries = 30;

	private const int ThrottlesBeforeWorldChange = 5;

	private const int ReadPauseMinMs = 1000;

	private const int ReadPauseMaxMs = 3000;

	private const int CloseTimeoutMs = 3000;

	private const int PollFrames = 2;

	private readonly MarketListing[] listings = new MarketListing[100];

	private readonly HashSet<ulong> refusedRetainers = new HashSet<ulong>();

	private readonly HashSet<ulong> passedOver = new HashSet<ulong>();

	private MarketHooks? hooks;

	private SentPurchase? sent;

	private int boardReopens;

	private int purchases;

	private int boughtThisVisit;

	private int throttles;

	private bool leaveOnThrottle;

	private bool throttledOut;

	private LocString rereadReason = L.Market.FailThrottled;

	private const int MaxWorldHops = 2;

	private const int PriceQueryTimeoutMs = 15000;

	private readonly HashSet<uint> excludedWorlds = new HashSet<uint>();

	private Dictionary<uint, ItemListings>? prices;

	private MarketHooks Answers => hooks ?? throw new InvalidOperationException("The market board's answers are not hooked.");

	private async Task BuyAhead(Plugin plugin)
	{
		Configuration configuration = plugin.Configuration;
		if (!configuration.MarketBuyAhead || session == null)
		{
			return;
		}
		TreasureTier? treasureTier = boughtTier;
		if (!treasureTier.HasValue)
		{
			return;
		}
		TreasureTier tier = treasureTier.GetValueOrDefault();
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		if (session.StopAfterMap || (configuration.RunMapLimit > 0 && session.MapsRun + 2 > configuration.RunMapLimit))
		{
			Diag("Market: the run ends after the next map, so none is bought ahead.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
			return;
		}
		if (HeldMapReader.TryRead(plugin.Catalog, out var _) || !DecipherOps.Unlocked() || DutyWatcher.InContent())
		{
			Diag("Market: a map is already deciphered, or deciphering is not possible here; not buying one ahead.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
			return;
		}
		await CloseBoard();
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		Status = "Deciphering " + tier.Name;
		Diag("Market: deciphering " + tier.Name + " at the board, so a second map can be bought ahead.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
		Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatStarted, tier.Name));
		if (!NpcInteraction.PlayerReady())
		{
			await WaitUntilTimed(NpcInteraction.PlayerReady, 15000, "decipher at the board");
		}
		DecipherIssue decipherIssue = await DecipherMap(tier, DecipherRoute.Menu);
		if (decipherIssue != DecipherIssue.None)
		{
			Diag($"Market: deciphering at the board failed ({decipherIssue}); not buying one ahead.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
			return;
		}
		Svc.Chat.Print("[ATM] " + Loc.T(L.Decipher.ChatDone, tier.Name));
		List<TreasureTier> list = MarketRules.Candidates(plugin, session, onlyRank);
		if (list.Count != 0 && !CancelToken.IsCancellationRequested)
		{
			Diag($"Market: buying a second map ahead on this board ({list.Count} tier(s) to try).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
			boughtTier = null;
			MapSupplyAnswer mapSupplyAnswer = await Visit(configuration, list);
			if (mapSupplyAnswer.Outcome == MapSupplyOutcome.Supplied)
			{
				Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatBoughtAhead));
				return;
			}
			Diag($"Market: no map bought ahead ({mapSupplyAnswer.Outcome}); the next one is bought when it is needed.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Ahead.cs");
		}
	}

	private const int SaddlebagBuyTarget = 3;

	private readonly HashSet<byte> saddlebagFullTiers = new HashSet<byte>();

	private async Task BuyIntoSaddlebag(Plugin plugin)
	{
		Configuration configuration = plugin.Configuration;
		await StoreTimewornInSaddlebag(plugin);
		while (boughtThisVisit < SaddlebagBuyTarget)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return;
			}
			if (session == null || session.StopAfterMap)
			{
				return;
			}
			if (configuration.RunMapLimit > 0 && session.MapsRun + boughtThisVisit + 1 > configuration.RunMapLimit)
			{
				Diag("Market: the run's map limit leaves no room for another map; not buying into the saddlebag.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				return;
			}
			if (DutyWatcher.InContent())
			{
				Diag("Market: inside content, where the saddlebag cannot open; not buying into it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				return;
			}
			List<TreasureTier> list = MarketRules.Candidates(plugin, session, onlyRank);
			if (list.Count == 0)
			{
				Diag("Market: no tier is left to buy into the saddlebag.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				return;
			}
			boughtTier = null;
			Status = "Buying into the saddlebag";
			Diag($"Market: buying another map into the saddlebag ({boughtThisVisit}/{SaddlebagBuyTarget} so far, {list.Count} tier(s) to try).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
			MapSupplyAnswer answer = await Visit(configuration, list);
			if (answer.Outcome != MapSupplyOutcome.Supplied)
			{
				Diag($"Market: no map bought into the saddlebag ({answer.Outcome}); stopping.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				return;
			}
			if (boughtThisVisit < SaddlebagBuyTarget)
			{
				await StoreTimewornInSaddlebag(plugin);
			}
		}
	}

	private async Task StoreTimewornInSaddlebag(Plugin plugin)
	{
		TreasureCatalog catalog = plugin.Catalog;
		OwnedMap[] maps = MapBag.Read(catalog).ToArray().Where((OwnedMap m) => !saddlebagFullTiers.Contains(m.Tier.Rank)).ToArray();
		if (maps.Length == 0)
		{
			return;
		}
		await CloseBoard();
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		bool openedHere = !SaddlebagOps.IsOpen();
		try
		{
			if (openedHere)
			{
				Status = "Opening the saddlebag";
				Diag($"Market: opening the saddlebag to store {maps.Length} map(s).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				if (!(await WaitUntilTimed(() => SaddlebagOps.OpenAndShown(), 5000, "saddlebag window", 1)))
				{
					Warn("Market: the saddlebag did not open; the bought maps stay in the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
					return;
				}
			}
			if (!(await WaitUntilTimed(() => SaddlebagMaps.Loaded(catalog), 5000, "saddlebag contents")))
			{
				Warn("Market: the saddlebag contents never loaded; the bought maps stay in the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
				return;
			}
			for (int i = 0; i < maps.Length; i++)
			{
				if (CancelToken.IsCancellationRequested)
				{
					return;
				}
				await MoveOneToSaddlebag(plugin, maps[i]);
			}
		}
		finally
		{
			SaddlebagOps.CloseMenuNow();
			if (openedHere)
			{
				SaddlebagOps.CloseNow();
			}
		}
	}

	private async Task MoveOneToSaddlebag(Plugin plugin, OwnedMap map)
	{
		TreasureCatalog catalog = plugin.Catalog;
		TreasureTier tier = map.Tier;
		int heldBefore = MapsHeld(catalog, tier);
		if (heldBefore == 0)
		{
			return;
		}
		if (Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(tier.TimewornItemId)?.IsUnique == true)
		{
			ReadOnlySpan<OwnedMap> saddlebagMaps = SaddlebagMaps.Read(catalog);
			for (int i = 0; i < saddlebagMaps.Length; i++)
			{
				if (saddlebagMaps[i].Tier.Rank == tier.Rank)
				{
					saddlebagFullTiers.Add(tier.Rank);
					Diag($"Market: the saddlebag already holds {tier.Name}; the copy in the bags stays.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
					return;
				}
			}
		}
		Status = "Storing " + tier.Name;
		Diag($"Market: moving {tier.Name} (item {tier.TimewornItemId}) into the saddlebag from {map.Container} slot {map.Slot} ({heldBefore} held).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
		if (!(await WaitUntilTimed(() => SaddlebagOps.ItemMenuShown(map.Container, map.Slot), 4000, "saddlebag item menu", 1)))
		{
			Warn($"Market: the item menu of {map.Container} slot {map.Slot} did not open; {tier.Name} stays in the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
			return;
		}
		string[] array = SaddlebagOps.MenuEntries();
		int entry = SaddlebagOps.FindAddAll(array);
		if (entry == -1)
		{
			Warn("Market: no Add All to Saddlebag entry among [" + string.Join(" | ", array) + "]; " + tier.Name + " stays in the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
			return;
		}
		if (!(await WaitUntilTimed(() => SaddlebagOps.ChooseAddAll(entry), 4000, "saddlebag add all", 1)))
		{
			Warn("Market: the Add All entry could not be chosen; " + tier.Name + " stays in the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
			return;
		}
		if (!(await WaitUntilTimed(() => MapsHeld(catalog, tier) < heldBefore, 5000, "map stored in the saddlebag")))
		{
			saddlebagFullTiers.Add(tier.Rank);
			Warn($"Market: {tier.Name} did not leave the bags in time; the saddlebag may already hold this unique map.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
			return;
		}
		Diag("Market: " + tier.Name + " is in the saddlebag now.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.Saddlebag.cs");
	}

	protected override async Task<MapSupplyAnswer> Supply()
	{
		Plugin plugin = Plugin.Instance;
		boughtThisVisit = 0;
		List<TreasureTier> list = MarketRules.Candidates(plugin, session, onlyRank);
		if (list.Count == 0)
		{
			Diag("Market: no tier is left to buy.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return MapSupplyAnswer.Empty(L.Market.ReasonAllHeld);
		}
		hooks = MarketHooks.Shared();
		if (hooks == null)
		{
			return Fail(L.Market.ReasonUnsupported);
		}
		using (CancelToken.Register(CloseBoardNow))
		{
			_ = 2;
			try
			{
				MapSupplyAnswer answer = await VisitCheapestWorld(plugin.Configuration, list);
				if (answer.Outcome == MapSupplyOutcome.Supplied)
				{
					await BuyAhead(plugin);
					if (plugin.Configuration.MarketSaddlebagStore && session != null && boughtThisVisit > 0)
					{
						await BuyIntoSaddlebag(plugin);
					}
				}
				if (!CancelToken.IsCancellationRequested)
				{
					await CloseBoard();
				}
				return answer;
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				CloseBoardNow();
				throw;
			}
			finally
			{
				SettleCutOff();
				hooks = null;
			}
		}
	}

	private async Task<MapSupplyAnswer> VisitCheapestWorld(Configuration configuration, List<TreasureTier> tiers)
	{
		MapSupplyAnswer? previous = null;
		uint throttledOn = 0u;
		bool waitOutThrottles = false;
		int hop = 0;
		MapSupplyAnswer mapSupplyAnswer;
		while (true)
		{
			uint travelledTo = await MoveToCheapestWorld(configuration, tiers, throttledOn);
			if (CancelToken.IsCancellationRequested)
			{
				return MapSupplyAnswer.Cancelled;
			}
			if (throttledOn != 0 && travelledTo == 0)
			{
				Diag("Market: no other world qualifies; waiting on the board on " + Worlds.NameOf(throttledOn) + " instead.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
				excludedWorlds.Remove(throttledOn);
				waitOutThrottles = true;
			}
			throttledOn = 0u;
			if (previous.HasValue)
			{
				MapSupplyAnswer valueOrDefault = previous.GetValueOrDefault();
				if (travelledTo == 0)
				{
					return valueOrDefault;
				}
			}
			leaveOnThrottle = !waitOutThrottles && hop < 2 && CanVisitWorlds(configuration);
			mapSupplyAnswer = await Visit(configuration, tiers);
			leaveOnThrottle = false;
			if (throttledOut)
			{
				throttledOut = false;
				uint current = Worlds.Current;
				Diag($"Market: the board on {Worlds.NameOf(current)} asked to wait {5} times; looking for another world.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
				throttledOn = current;
				excludedWorlds.Add(current);
				await CloseBoard();
			}
			else
			{
				if (mapSupplyAnswer.Outcome != MapSupplyOutcome.Empty || mapSupplyAnswer.Reason.Key != L.Market.EmptyNothingUnderCap.Key || travelledTo == 0 || hop >= 2)
				{
					break;
				}
				previous = mapSupplyAnswer;
				Diag("Market: " + Worlds.NameOf(travelledTo) + " had nothing to buy after all; trying the next cheapest world.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
				excludedWorlds.Add(travelledTo);
				await CloseBoard();
			}
			hop++;
		}
		return mapSupplyAnswer;
	}

	private async Task<MapSupplyAnswer> Visit(Configuration configuration, List<TreasureTier> tiers)
	{
		Diag($"Market: {tiers.Count} tier(s) to try, {MarketRules.BudgetLeft(configuration, session)} gil of budget left, {MarketBoardOps.Gil()} gil held, {configuration.MarketKeepGil} to keep.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		if (!(await OpenBoard(MarketBoards.Resolve(configuration.MarketBoard))))
		{
			return CancelToken.IsCancellationRequested ? MapSupplyAnswer.Cancelled : Fail(L.Market.FailBoard);
		}
		for (int index = 0; index < tiers.Count; index++)
		{
			MapSupplyAnswer? mapSupplyAnswer = await BuyTier(configuration, tiers[index]);
			if (mapSupplyAnswer.HasValue)
			{
				return mapSupplyAnswer.GetValueOrDefault();
			}
		}
		return MapSupplyAnswer.Empty(L.Market.EmptyNothingUnderCap);
	}

	private async Task<MapSupplyAnswer?> BuyTier(Configuration configuration, TreasureTier tier)
	{
		passedOver.Clear();
		purchases = 0;
		throttles = 0;
		for (int request = 1; request <= 3; request++)
		{
			if (purchases >= 3)
			{
				return Fail(rereadReason);
			}
			if (request > 1)
			{
				await DelayMs(2500 * (request - 1));
			}
			if (CancelToken.IsCancellationRequested)
			{
				return MapSupplyAnswer.Cancelled;
			}
			var (listingsRead, count) = await ReadListings(tier);
			switch (listingsRead)
			{
			case ListingsRead.Throttled:
				if (!(await WaitOutThrottle()))
				{
					return GaveUpWaiting();
				}
				request--;
				continue;
			case ListingsRead.BoardLost:
				return Fail(L.Market.FailBoard);
			case ListingsRead.Interfered:
				return Fail(L.Market.FailInterfered);
			case ListingsRead.Retry:
				continue;
			}
			var (tierStep, value) = await TryListings(configuration, tier, count);
			switch (tierStep)
			{
			case TierStep.NextTier:
				return null;
			case TierStep.Done:
				return value;
			}
		}
		return CancelToken.IsCancellationRequested ? MapSupplyAnswer.Cancelled : Fail(rereadReason);
	}

	private async Task<(TierStep Step, MapSupplyAnswer Answer)> TryListings(Configuration configuration, TreasureTier tier, int count)
	{
		int cap = MarketRules.CapOf(configuration, tier.Rank);
		while (purchases < 3)
		{
			if (!TryPickCheapest(count, cap, MarketRules.Spendable(configuration, session), out var pick, out var overBudget))
			{
				ReportNothingToBuy(tier, cap, count, overBudget);
				return (Step: TierStep.NextTier, Answer: default);
			}
			Attempt attempt = await Buy(configuration, tier, pick);
			if ((attempt - 6 > Attempt.OwnRetainer && attempt != Attempt.Cancelled) || 1 == 0)
			{
				purchases++;
			}
			switch (attempt)
			{
			case Attempt.Bought:
				boughtTier = tier;
				return (Step: TierStep.Done, Answer: MapSupplyAnswer.Supplied);
			case Attempt.OwnRetainer:
				refusedRetainers.Add(pick.RetainerId);
				break;
			case Attempt.ListingGone:
				passedOver.Add(pick.ListingId);
				break;
			case Attempt.UniqueHeld:
				session?.SkipMarketTier(tier.Rank);
				Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatUniqueHeld, tier.Name));
				return (Step: TierStep.NextTier, Answer: default);
			case Attempt.BagFull:
				return (Step: TierStep.Done, Answer: Fail(L.Market.ReasonBagFull));
			case Attempt.NotEnoughGil:
				return (Step: TierStep.Done, Answer: OutOfGil());
			case Attempt.NotLanded:
				return (Step: TierStep.Done, Answer: Fail(L.Market.FailNotLanded));
			case Attempt.Cancelled:
				return (Step: TierStep.Done, Answer: MapSupplyAnswer.Cancelled);
			case Attempt.Throttled:
				if (!(await WaitOutThrottle()))
				{
					return (Step: TierStep.Done, Answer: GaveUpWaiting());
				}
				break;
			case Attempt.Stale:
				rereadReason = L.Market.FailListingsChanged;
				return (Step: TierStep.Reread, Answer: default);
			default:
				return (Step: TierStep.Done, Answer: Fail(L.Market.FailNoAnswer));
			}
		}
		return (Step: TierStep.Done, Answer: Fail(L.Market.FailListingsChanged));
	}

	private async Task<(ListingsRead Read, int Count)> ReadListings(TreasureTier tier)
	{
		Status = "Reading the listings of " + tier.Name;
		int num = MarketRequestGate.WaitMs();
		if (num > 0)
		{
			await DelayMs(num);
		}
		if (!(await EnsureBoardOpen()))
		{
			return (Read: CancelToken.IsCancellationRequested ? ListingsRead.Retry : ListingsRead.BoardLost, Count: 0);
		}
		if (CancelToken.IsCancellationRequested)
		{
			return (Read: ListingsRead.Retry, Count: 0);
		}
		uint itemId = tier.TimewornItemId;
		int sequence = Answers.Listings.Sequence;
		if (!MarketBoardOps.RequestListings(itemId))
		{
			Warn("Market: the game did not send the listing request for " + tier.Name + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			rereadReason = L.Market.FailNoAnswer;
			return (Read: ListingsRead.Retry, Count: 0);
		}
		MarketRequestGate.NoteRequest();
		if (!(await WaitUntilTimed(() => Answers.Listings.Sequence != sequence, 8000, "market listings answer", 2)))
		{
			rereadReason = L.Market.FailNoAnswer;
			return (Read: ListingsRead.Retry, Count: 0);
		}
		ListingsAnswer answer = Answers.Listings;
		if (answer.Error != 0)
		{
			string value = ((answer.Error == 1879048195) ? ", the rate limit" : string.Empty);
			Diag($"Market: the listing request for {tier.Name} was refused with status 0x{answer.Error:X8}{value}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return (Read: ListingsRead.Throttled, Count: 0);
		}
		if (answer.Count == 0)
		{
			Diag("Market: no " + tier.Name + " is listed.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return (Read: ListingsRead.Read, Count: 0);
		}
		bool flag = await WaitUntilTimed(() => MarketBoardOps.ListingsComplete(itemId, answer.Count) || MarketBoardOps.SearchedItem() != itemId, 10000, "market listings complete", 2);
		if (MarketBoardOps.SearchedItem() != itemId)
		{
			Warn($"Market: the board's search moved to item {MarketBoardOps.SearchedItem()} while {tier.Name} was read.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return (Read: ListingsRead.Interfered, Count: 0);
		}
		if (!flag)
		{
			Diag($"Market: {answer.Count} listing(s) of {tier.Name} were promised, but not all of them arrived.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			rereadReason = L.Market.FailNoAnswer;
			return (Read: ListingsRead.Retry, Count: 0);
		}
		int num2 = MarketBoardOps.ReadListings(itemId, answer.Count, listings);
		Diag($"Market: {answer.Count} listing(s) of {tier.Name} in, {num2} usable.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		return (Read: ListingsRead.Read, Count: num2);
	}

	private async Task<bool> WaitOutThrottle()
	{
		throttles++;
		if (leaveOnThrottle && throttles >= 5)
		{
			throttledOut = true;
			return false;
		}
		if (throttles > 30)
		{
			Warn($"Market: the board asked to wait {30} times for this tier; giving up on the visit.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return false;
		}
		Diag($"Market: the board asked to wait ({throttles}/{30}); trying again in {2000} ms.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		Status = "Waiting for the market board";
		await DelayMs(2000);
		return !CancelToken.IsCancellationRequested;
	}

	private MapSupplyAnswer GaveUpWaiting()
	{
		if (!CancelToken.IsCancellationRequested)
		{
			if (!throttledOut)
			{
				return Fail(L.Market.FailThrottled);
			}
			return MapSupplyAnswer.Failed(L.Market.FailThrottled);
		}
		return MapSupplyAnswer.Cancelled;
	}

	private bool TryPickCheapest(int count, int cap, long spendable, out MarketListing pick, out bool overBudget)
	{
		pick = default;
		overBudget = false;
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			MarketListing marketListing = listings[i];
			if (marketListing.Quantity == 1 && marketListing.UnitPrice <= cap && !passedOver.Contains(marketListing.ListingId) && !refusedRetainers.Contains(marketListing.RetainerId) && !MarketBoardOps.IsOwnRetainer(marketListing.RetainerId))
			{
				if (marketListing.Total > spendable)
				{
					overBudget = true;
				}
				else if (!flag || (marketListing.UnitPrice <= pick.UnitPrice && (marketListing.UnitPrice != pick.UnitPrice || marketListing.TotalTax < pick.TotalTax)))
				{
					pick = marketListing;
					flag = true;
				}
			}
		}
		return flag;
	}

	private async Task<Attempt> Buy(Configuration configuration, TreasureTier tier, MarketListing listing)
	{
		Status = "Buying " + tier.Name;
		await DelayMs(Random.Shared.Next(1000, 3001));
		if (CancelToken.IsCancellationRequested)
		{
			return Attempt.Cancelled;
		}
		uint timewornItemId = tier.TimewornItemId;
		if (!MarketBoardOps.SearchOpen() || !MarketBoardOps.StillListed(in listing, timewornItemId))
		{
			Diag($"Market: the board closed, or listing {listing.ListingId:X} changed or left it, before the purchase; reading the listings again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return Attempt.Stale;
		}
		long num = MarketRules.Spendable(configuration, session);
		if (listing.Total > num)
		{
			Diag($"Market: listing {listing.ListingId:X} at {listing.Total} gil with tax no longer fits the {num} gil that may be spent; reading the listings again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return Attempt.Stale;
		}
		TreasureCatalog catalog = Plugin.Instance.Catalog;
		uint num2 = MarketBoardOps.Gil();
		int num3 = MapsHeld(catalog, in tier);
		int sequence = Answers.Purchase.Sequence;
		Diag($"Market: buying {tier.Name}, listing {listing.ListingId:X} of retainer {listing.RetainerId:X} at {listing.UnitPrice} gil plus {listing.TotalTax} tax, with {num2} gil and {num3} held.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		sent = new SentPurchase(tier, listing, num2, num3, sequence);
		if (!MarketBoardOps.Purchase(in listing, timewornItemId))
		{
			Warn("Market: the game did not take the purchase; whether it went out is left to its answer and the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			return await SettleUnanswered(catalog);
		}
		if (!(await WaitUntilTimed(() => Answers.Purchase.Sequence != sequence, 10000, "market purchase answer", 2)))
		{
			return await SettleUnanswered(catalog);
		}
		return await TakeAnswer(catalog);
	}

	private async Task<Attempt> TakeAnswer(TreasureCatalog catalog)
	{
		SentPurchase purchase = sent.GetValueOrDefault();
		PurchaseAnswer purchase2 = Answers.Purchase;
		PurchaseResult purchaseResult = MarketReplies.Classify(purchase2.MessageId);
		Diag($"Market: the game answered the purchase with message {purchase2.MessageId} for item {purchase2.ItemId}, read as {purchaseResult}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		if (purchaseResult != PurchaseResult.Bought)
		{
			sent = null;
			return ToAttempt(purchaseResult);
		}
		await WaitUntilTimed(() => MapsHeld(catalog, purchase.Tier) > purchase.HeldBefore && MarketBoardOps.Gil() < purchase.GilBefore, 5000, "market purchase landed", 2);
		RecordPurchase();
		if (MapsHeld(catalog, purchase.Tier) > purchase.HeldBefore)
		{
			return Attempt.Bought;
		}
		if (CancelToken.IsCancellationRequested)
		{
			return Attempt.Cancelled;
		}
		Warn("Market: the game accepted the purchase of " + purchase.Tier.Name + ", but no map reached the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		return Attempt.NotLanded;
	}

	private async Task<Attempt> SettleUnanswered(TreasureCatalog catalog)
	{
		SentPurchase purchase = sent.GetValueOrDefault();
		Diag("Market: the purchase got no answer yet; watching for one and checking the bags.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		await WaitUntilTimed(() => Answers.Purchase.Sequence != purchase.Sequence || MapsHeld(catalog, purchase.Tier) > purchase.HeldBefore, 3000, "market purchase settled", 2);
		if (Answers.Purchase.Sequence != purchase.Sequence)
		{
			return await TakeAnswer(catalog);
		}
		if (MapsHeld(catalog, purchase.Tier) > purchase.HeldBefore)
		{
			RecordPurchase();
			return Attempt.Bought;
		}
		if (CancelToken.IsCancellationRequested)
		{
			return Attempt.Cancelled;
		}
		sent = null;
		Warn("Market: the purchase got no answer and no map reached the bags; this visit sends no other.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		return Attempt.Unanswered;
	}

	private void RecordPurchase()
	{
		SentPurchase? sentPurchase = sent;
		if (sentPurchase.HasValue)
		{
			SentPurchase purchase = sentPurchase.GetValueOrDefault();
			sent = null;
			boughtThisVisit++;
			int value = Charge(in purchase);
			Diag($"Market: bought {purchase.Tier.Name} for {value} gil (listed at {purchase.Listing.Total} with tax).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatBought, purchase.Tier.Name, value.ToString("N0", Loc.Culture)));
		}
	}

	private void SettleCutOff()
	{
		SentPurchase? sentPurchase = sent;
		if (!sentPurchase.HasValue)
		{
			return;
		}
		SentPurchase purchase = sentPurchase.GetValueOrDefault();
		if (hooks != null)
		{
			sent = null;
			PurchaseAnswer purchase2 = hooks.Purchase;
			bool flag = purchase2.Sequence != purchase.Sequence;
			if (!flag || MarketReplies.Classify(purchase2.MessageId) == PurchaseResult.Bought)
			{
				int value = Charge(in purchase);
				Diag($"Market: the visit was cut off with the purchase of {purchase.Tier.Name} {(flag ? "accepted" : "unanswered")}; {value} gil charged to the run.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			}
		}
	}

	private int Charge(in SentPurchase purchase)
	{
		long num = (long)purchase.GilBefore - (long)MarketBoardOps.Gil();
		int num2 = (int)((num > 0) ? Math.Min(num, purchase.Listing.Total) : purchase.Listing.Total);
		session?.RecordPurchase(num2);
		return num2;
	}

	private MapSupplyAnswer OutOfGil()
	{
		if (session == null)
		{
			return Fail(L.Market.FailNotEnoughGil);
		}
		session.StopMarket();
		Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatStoppedGil));
		return MapSupplyAnswer.Empty(L.Market.ReasonStopped);
	}

	private void ReportNothingToBuy(TreasureTier tier, int cap, int count, bool overBudget)
	{
		Diag($"Market: nothing to buy for {tier.Name} from {count} usable listing(s) under a cap of {cap} gil (over the budget or the gil to keep: {overBudget}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		string text = (overBudget ? Loc.T(L.Market.ChatOverBudget, tier.Name) : Loc.T(L.Market.ChatNoneUnderCap, tier.Name, cap.ToString("N0", Loc.Culture)));
		Svc.Chat.Print("[ATM] " + text);
	}

	private async Task<bool> OpenBoard(CityBoard board)
	{
		if (MarketBoardOps.SearchOpen())
		{
			return true;
		}
		if (!BoardNearby())
		{
			string city = TerritoryNames.Of(board.TerritoryId);
			Status = "Travelling to the market board in " + city;
			Diag($"Market: heading to the board in {city} ({board.TerritoryId}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
			if (!(await TravelTo(board.TerritoryId, board.Position, 6f)))
			{
				Warn("Market: could not reach the board in " + city + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
				return false;
			}
		}
		return await InteractWithBoard();
	}

	private async Task<bool> EnsureBoardOpen()
	{
		if (MarketBoardOps.SearchOpen())
		{
			return true;
		}
		if (boardReopens >= 2)
		{
			return false;
		}
		boardReopens++;
		Diag("Market: the board's window is closed; opening it again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		return await InteractWithBoard();
	}

	private async Task<bool> InteractWithBoard()
	{
		Status = "Opening the market board";
		for (int attempt = 1; attempt <= 2; attempt++)
		{
			string scope = $"{"market"}-board#{attempt}";
			IGameObject target = await ApproachObject(MarketBoardOps.FindNearestBoard, "the market board", scope);
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			bool flag = target == null;
			if (!flag)
			{
				flag = !(await ReadyToInteract(scope));
			}
			if (!flag && await InteractWithObject(target, MarketBoardOps.SearchOpen, scope))
			{
				Diag("Market: the board is open.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
				return true;
			}
		}
		return false;
	}

	private async Task CloseBoard()
	{
		if (MarketBoardOps.CloseNextWindow() && !(await WaitUntilTimed(() => !MarketBoardOps.CloseNextWindow(), 3000, "market windows closed", 2)))
		{
			MarketBoardOps.CloseAll();
			Warn("Market: a board window stayed open after its own close; closed it directly.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		}
	}

	private void CloseBoardNow()
	{
		try
		{
			MarketBoardOps.CloseAll();
		}
		catch (Exception ex)
		{
			Warn("Market: closing the board's windows at once threw: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.cs");
		}
	}

	private static MapSupplyAnswer Fail(LocString reason)
	{
		Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatFailed, Loc.T(reason)));
		return MapSupplyAnswer.Failed(reason);
	}

	private static bool BoardNearby()
	{
		IGameObject gameObject = MarketBoardOps.FindNearestBoard();
		if (gameObject != null)
		{
			IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				return Vector3.Distance(localPlayer.Position, gameObject.Position) <= 15f;
			}
		}
		return false;
	}

	private static int MapsHeld(TreasureCatalog catalog, in TreasureTier tier)
	{
		if (!MapBag.TryFind(catalog, tier.Rank, out var map))
		{
			return 0;
		}
		return map.Count;
	}

	private static Attempt ToAttempt(PurchaseResult result)
	{
		return result switch
		{
			PurchaseResult.Throttled => Attempt.Throttled, 
			PurchaseResult.UniqueHeld => Attempt.UniqueHeld, 
			PurchaseResult.BagFull => Attempt.BagFull, 
			PurchaseResult.NotEnoughGil => Attempt.NotEnoughGil, 
			PurchaseResult.OwnRetainer => Attempt.OwnRetainer, 
			_ => Attempt.ListingGone, 
		};
	}

	private bool CanVisitWorlds(Configuration configuration, bool log = false)
	{
		if (!configuration.MarketCrossWorld)
		{
			return false;
		}
		string text;
		if (session == null)
		{
			text = "a purchase outside a run stays on this world";
		}
		else if (LifestreamIPC.Instance.IsAvailable)
		{
			text = (PartyPresence.InParty() ? "in a party, so buying on this world instead of visiting another" : null);
		}
		else
		{
			text = "cross-world buying is on but Lifestream is not loaded; buying on this world";
		}
		if ((text != null) & log)
		{
			Diag("Market: " + text + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
		}
		return text == null;
	}

	private async Task<uint> MoveToCheapestWorld(Configuration configuration, List<TreasureTier> tiers, uint throttledOn = 0u)
	{
		if (!CanVisitWorlds(configuration, log: true))
		{
			return 0u;
		}
		uint here = Worlds.Current;
		string dataCenter = Worlds.DataCenterOf(here);
		if (here == 0 || dataCenter.Length == 0)
		{
			return 0u;
		}
		if (prices == null)
		{
			prices = await QueryPrices(dataCenter, tiers);
		}
		if (prices == null)
		{
			return 0u;
		}
		long spendable = MarketRules.Spendable(configuration, session);
		DateTimeOffset now = DateTimeOffset.UtcNow;
		for (int i = 0; i < tiers.Count; i++)
		{
			TreasureTier treasureTier = tiers[i];
			if (!prices.TryGetValue(treasureTier.TimewornItemId, out ItemListings item))
			{
				Diag($"Market: Universalis has nothing on {treasureTier.Name} in {dataCenter}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
				continue;
			}
			List<WorldListing> list = item.Listings;
			int num = MarketRules.CapOf(configuration, treasureTier.Rank);
			HashSet<uint> refused = new HashSet<uint>();
			HashSet<uint> allowed = new HashSet<uint>();
			HashSet<uint> stale = new HashSet<uint>();
			WorldListing? listing = Cheapest(list, num, spendable, Elsewhere);
			WorldListing? listing2 = (excludedWorlds.Contains(here) ? ((WorldListing?)null) : Cheapest(list, num, spendable, (uint worldId) => worldId == here));
			if (!listing.HasValue && !listing2.HasValue)
			{
				string value = ((list.Count == 0) ? "none" : $"{list.Min((WorldListing worldListing) => worldListing.UnitPrice)} gil");
				Diag($"Market: Universalis shows no {treasureTier.Name} under {num} gil that can be bought in {dataCenter} ({list.Count} listing(s), lowest {value}, {refused.Count} world(s) Lifestream would not visit, {stale.Count} with listings too old).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
				continue;
			}
			if (listing.HasValue)
			{
				WorldListing best = listing.GetValueOrDefault();
				if (!listing2.HasValue || listing2.GetValueOrDefault().UnitPrice - best.UnitPrice >= configuration.MarketCrossWorldMinSavings)
				{
					string text = Worlds.NameOf(best.WorldId);
					Diag($"Market: Universalis lists {treasureTier.Name} at {best.UnitPrice} gil on {text}, {Describe(listing2)} on {Worlds.NameOf(here)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
					if (throttledOn != 0)
					{
						Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatThrottledWorld, Worlds.NameOf(throttledOn)));
					}
					Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatCheapestWorld, treasureTier.Name, text, best.UnitPrice.ToString("N0", Loc.Culture)));
					CloseBoardNow();
					uint aetheryteId = MarketBoards.Resolve(configuration.MarketBoard).AetheryteId;
					return (await ChangeWorld(best.WorldId, "market-world", aetheryteId)) ? best.WorldId : 0u;
				}
			}
			Diag($"Market: a trip for {treasureTier.Name} saves too little ({Describe(listing2)} on {Worlds.NameOf(here)}, {Describe(listing)} elsewhere); staying.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
			return 0u;
			bool Elsewhere(uint worldId)
			{
				if (worldId == here || excludedWorlds.Contains(worldId) || refused.Contains(worldId) || stale.Contains(worldId))
				{
					return false;
				}
				if (!item.Fresh(worldId, now))
				{
					stale.Add(worldId);
					return false;
				}
				if (allowed.Contains(worldId) || LifestreamIPC.Instance.CanVisit(Worlds.NameOf(worldId)))
				{
					allowed.Add(worldId);
					return true;
				}
				refused.Add(worldId);
				return false;
			}
		}
		return 0u;
	}

	private async Task<Dictionary<uint, ItemListings>?> QueryPrices(string dataCenter, List<TreasureTier> tiers)
	{
		Status = "Comparing map prices across " + dataCenter;
		List<uint> itemIds = tiers.Select((TreasureTier tier) => tier.TimewornItemId).Distinct().ToList();
		Task<Dictionary<uint, ItemListings>> request = Universalis.Listings(dataCenter, itemIds, CancelToken);
		await WaitUntilTimed(() => request.IsCompleted, 15000, "universalis prices");
		if (request.IsCompletedSuccessfully)
		{
			return request.Result;
		}
		string text = ((!request.IsCompleted) ? "no answer in time" : (request.Exception?.GetBaseException().Message ?? "cancelled"));
		Warn("Market: could not read prices from Universalis (" + text + "); buying on this world.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\MarketBuyTask.World.cs");
		return null;
	}

	private static WorldListing? Cheapest(List<WorldListing> listings, int cap, long spendable, Func<uint, bool> onWorld)
	{
		WorldListing? result = null;
		for (int i = 0; i < listings.Count; i++)
		{
			WorldListing value = listings[i];
			if (value.Quantity != 1 || value.UnitPrice <= 0 || value.UnitPrice > cap || value.UnitPrice + value.Tax > spendable || !onWorld(value.WorldId))
			{
				continue;
			}
			if (result.HasValue)
			{
				WorldListing valueOrDefault = result.GetValueOrDefault();
				if (value.UnitPrice >= valueOrDefault.UnitPrice)
				{
					continue;
				}
			}
			result = value;
		}
		return result;
	}

	private static string Describe(WorldListing? listing)
	{
		if (listing.HasValue)
		{
			WorldListing valueOrDefault = listing.GetValueOrDefault();
			return $"{valueOrDefault.UnitPrice} gil";
		}
		return "none";
	}
}
