using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Supply;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoBuyMap(byte rank) : AutoCommon
{
	public static void HandleCommand(string query, Plugin plugin)
	{
		TreasureTier found;
		OwnedMap map;
		if (query.Length == 0)
		{
			Start(plugin, 0);
		}
		else if (!MarketRules.TryFindTier(plugin.Catalog, query, out found))
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Decipher.ChatUnknownTier, query));
		}
		else if (!MarketRules.CanBeBought(in found))
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatNotTradable, found.Name));
		}
		else if (MarketRules.CapOf(plugin.Configuration, found.Rank) == 0)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatNoCap, found.Name));
		}
		else if (MapBag.TryFind(plugin.Catalog, found.Rank, out map))
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatInBags, found.Name));
		}
		else
		{
			Start(plugin, found.Rank);
		}
	}

	public static void Start(Plugin plugin, byte rank)
	{
		LocString entry = Refusal(plugin, rank);
		if (entry.Key != null)
		{
			RunLog.Info("Market buy refused: " + entry.Key + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoBuyMap.cs");
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatRefused, Loc.T(entry)));
		}
		else
		{
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Market.ChatStarted));
			clib.Services.Svc.Automation.Start(new AutoBuyMap(rank));
		}
	}

	public static LocString Refusal(Plugin plugin, byte rank)
	{
		if (!ECommons.DalamudServices.Svc.ClientState.IsLoggedIn || ECommons.DalamudServices.Svc.Objects.LocalPlayer == null)
		{
			return L.Decipher.NotLoggedIn;
		}
		if (plugin.Controller.SessionSnapshot != null)
		{
			return L.Decipher.RunActive;
		}
		if (clib.Services.Svc.Automation.CurrentTask != null)
		{
			return L.Decipher.TaskRunning;
		}
		if (!ExternalPlugins.AllRequiredInstalled())
		{
			return L.Treasure.DetailSetupNeeded;
		}
		if (!DecipherOps.Unlocked())
		{
			return L.Decipher.NotUnlocked;
		}
		MarketCheck marketCheck = MarketRules.Check(plugin, null, rank);
		if (!marketCheck.CanBuy)
		{
			return MarketRules.Reason(marketCheck.Blocker);
		}
		return default;
	}

	protected override async Task Execute()
	{
		MarketBuyTask task = new MarketBuyTask(null, rank);
		bool finished = false;
		await RunWithStatusFrom(task, async () =>
		{
			finished = await RunCancellable(task, 300000, "market-buy");
		});
		Exception fault = task.Fault;
		if (fault != null)
		{
			RunLog.Record(RunLogLevel.Error, fault, "Buying a map ended with an unexpected error", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoBuyMap.cs");
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatFailed, Loc.T(L.Market.FailUnexpected)));
			return;
		}
		if (CancelToken.IsCancellationRequested)
		{
			Diag("Market: the purchase was stopped.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoBuyMap.cs");
			return;
		}
		if (!finished)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatFailed, Loc.T(L.Market.FailTimedOut)));
			return;
		}
		MapSupplyAnswer answer = task.Answer;
		if (answer.Outcome == MapSupplyOutcome.Empty)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Market.ChatNothingBought, Loc.T(answer.Reason)));
		}
	}
}
