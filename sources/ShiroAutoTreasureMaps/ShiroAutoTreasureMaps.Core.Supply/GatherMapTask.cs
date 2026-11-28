using System;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Travel;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal sealed class GatherMapTask(bool forRun) : MapSupplyTask
{
	private const string StopWord = "stop";

	private const int DecipherTimeoutMs = 120000;

	public static void HandleCommand(string arguments, Plugin plugin)
	{
		Automation automation = clib.Services.Svc.Automation;
		if (arguments.Equals("stop", StringComparison.OrdinalIgnoreCase))
		{
			if (!(automation.CurrentTask is GatherMapTask))
			{
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Gather.ChatNotRunning));
				return;
			}
			automation.Stop();
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Gather.ChatStopped));
			return;
		}
		LocString? locString = CommandRefusal(plugin);
		if (locString.HasValue)
		{
			LocString valueOrDefault = locString.GetValueOrDefault();
			RunLog.Info("Gather refused: " + valueOrDefault.Key + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\GatherMapTask.cs");
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Gather.ChatRefused, Loc.T(valueOrDefault)));
		}
		else
		{
			automation.Start(new GatherMapTask(forRun: false));
		}
	}

	protected override async Task<MapSupplyAnswer> Supply()
	{
		Plugin plugin = Plugin.Instance;
		Status = "Checking the daily map";
		DailyMapRefusal dailyMapRefusal = DailyMapPlanner.Plan(plugin, forRun, honourAllowance: false, out var plan, out var _);
		if (dailyMapRefusal != DailyMapRefusal.None)
		{
			return Refused(DailyMapPlanner.Reason(dailyMapRefusal, default(AllowanceReading)));
		}
		AllowanceReading reading2 = await RefreshAllowance("gather start");
		if (CancelToken.IsCancellationRequested)
		{
			return MapSupplyAnswer.Cancelled;
		}
		if (reading2.State != AllowanceState.Available)
		{
			DailyMapRefusal refusal = ((reading2.State == AllowanceState.Waiting) ? DailyMapRefusal.AllowanceNotYet : DailyMapRefusal.AllowanceUnknown);
			return Refused(DailyMapPlanner.Reason(refusal, in reading2));
		}
		if (!GatherOps.HasFreeBagSlot())
		{
			return Failed(L.Gather.ReasonBagsFull);
		}
		Diag($"Supply: gathering the daily map as {plan.Gatherer} (level {plan.ClassLevel}, gearset {plan.GearsetIndex + 1}), group of level {plan.Group.Level}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\GatherMapTask.cs");
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Gather.ChatStarted, Loc.T(DailyMapPlanner.GathererName(plan.Gatherer)), TerritoryNames.Of(plan.Area.TerritoryId)));
		GatherAnswer gatherAnswer = await GatherDailyMap(plan, Math.Max(1, plugin.Configuration.DailyMapNodeVisits));
		if (gatherAnswer.MapItemId != 0 || gatherAnswer.Outcome == GatherOutcome.AllowanceUsed)
		{
			MapAllowance.MarkUsed();
		}
		if (gatherAnswer.Outcome != GatherOutcome.Cancelled)
		{
			MapAllowance.Request("after a gather attempt");
			plugin.Controller.SessionSnapshot?.NoteDailyGatherTried();
		}
		if (gatherAnswer.MapItemId != 0)
		{
			plugin.Controller.SessionSnapshot?.NoteMapGathered();
		}
		switch (gatherAnswer.Outcome)
		{
		case GatherOutcome.Cancelled:
			return MapSupplyAnswer.Cancelled;
		case GatherOutcome.NoMap:
		case GatherOutcome.AllowanceUsed:
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Gather.ChatNoMap, Loc.T(gatherAnswer.Reason)));
			return MapSupplyAnswer.Empty(gatherAnswer.Reason);
		case GatherOutcome.Failed:
			return Failed(gatherAnswer.Reason);
		default:
		{
			string arg = (plugin.Catalog.TryGetByTimewornItem(gatherAnswer.MapItemId, out var tier) ? tier.Name : gatherAnswer.MapItemId.ToString(CultureInfo.InvariantCulture));
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Gather.ChatGathered, arg));
			return (!forRun) ? MapSupplyAnswer.Supplied : (await DecipherGathered());
		}
		}
	}

	private async Task<MapSupplyAnswer> DecipherGathered()
	{
		BagDecipherTask decipher = new BagDecipherTask();
		await RunWithStatusFrom(decipher, () => RunCancellable(decipher, 120000, "gather-decipher"));
		Exception fault = decipher.Fault;
		if (fault != null)
		{
			ExceptionDispatchInfo.Throw(fault);
		}
		return decipher.Answer;
	}

	private static LocString? CommandRefusal(Plugin plugin)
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
		DailyMapRefusal dailyMapRefusal = DailyMapPlanner.Plan(plugin, honourSwitch: false, honourAllowance: false, out var _, out var _);
		if (dailyMapRefusal != DailyMapRefusal.None)
		{
			return DailyMapPlanner.Reason(dailyMapRefusal, default(AllowanceReading));
		}
		return null;
	}

	private MapSupplyAnswer Refused(LocString reason)
	{
		Diag("Supply: the daily map cannot be gathered (" + reason.Key + ").", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Supply\\GatherMapTask.cs");
		if (!forRun)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Gather.ChatRefused, Loc.T(reason)));
		}
		return MapSupplyAnswer.Empty(reason);
	}

	private static MapSupplyAnswer Failed(LocString reason)
	{
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Gather.ChatFailed, Loc.T(reason)));
		return MapSupplyAnswer.Failed(reason);
	}
}
