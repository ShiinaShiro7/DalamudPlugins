using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Player;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Supply;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoTreasureRun(TreasureSession session, TreasureProgress progress) : AutoCommon
{
	private enum LoopStep : byte
	{
		Continue,
		Stop
	}

	private const int PartyWaitMs = 60000;

	private const int PartyRetryShortestMs = 10000;

	private const int PartyRetryLongestMs = 20000;

	private const int HeldMapWaitMs = 3000;

	private const int HuntDutyWaitMs = 330000;

	private long partyWaitStartedAtMs;

	protected override async Task Execute()
	{
		try
		{
			await RunMaps();
		}
		catch (Exception exception)
		{
			session.RecordFault(exception, CancelToken);
			throw;
		}
		finally
		{
			ReleaseCombatMovement("run");
		}
	}

	private async Task RunMaps()
	{
		Plugin plugin = Plugin.Instance;
		while (!CancelToken.IsCancellationRequested)
		{
			if (!(await EnsureStanding()))
			{
				if (!CancelToken.IsCancellationRequested)
				{
					Finish(RunEnd.StillKnockedOut);
				}
				break;
			}
			if (!(await ReturnFromGatherer()))
			{
				if (!CancelToken.IsCancellationRequested)
				{
					Finish(RunEnd.SupplyFailed);
				}
				break;
			}
			PortalStep? portalStep = await PickUpDungeon(session, progress);
			if (portalStep.HasValue)
			{
				PortalStep valueOrDefault = portalStep.GetValueOrDefault();
				if (valueOrDefault == PortalStep.Stop)
				{
					break;
				}
				session.NoteMapCarriedThrough();
				continue;
			}
			RunEnd? runEnd = RunLimits.Reached(session, plugin.Configuration);
			if (runEnd.HasValue)
			{
				RunEnd valueOrDefault2 = runEnd.GetValueOrDefault();
				Finish(valueOrDefault2);
				break;
			}
			bool held = session.ActiveMap != null || HeldMapReader.TryRead(plugin.Catalog, out var _);
			bool flag = held && session.ActiveMap == null;
			if (flag)
			{
				flag = await BuySpareFirst(plugin) == LoopStep.Stop;
			}
			if (flag)
			{
				break;
			}
			LoopStep loopStep = ((!held) ? (await SupplyMap(plugin)) : (await RunMap(plugin)));
			if (loopStep != LoopStep.Stop)
			{
				continue;
			}
			break;
		}
	}

	private async Task<LoopStep> RunMap(Plugin plugin)
	{
		if (session.ActiveMap == null)
		{
			progress.SetPhase(TreasurePhase.Preparing);
			if (!(await HumanDelay(HumanAction.MoveOff, "run")))
			{
				return LoopStep.Stop;
			}
		}
		MapResult result = await RunHeldMap(session, progress);
		Exception mapFault = MapFault;
		if (mapFault != null)
		{
			session.RecordFault(mapFault, CancelToken);
			return LoopStep.Stop;
		}
		if (result.Outcome == MapOutcome.Cancelled || CancelToken.IsCancellationRequested)
		{
			return LoopStep.Stop;
		}
		if (result.Outcome == MapOutcome.Refused && result.Refusal != MapRefusal.PortalDug)
		{
			return await HandleRefusal(result);
		}
		if (result.PortalSeen || result.Refusal == MapRefusal.PortalDug)
		{
			switch (await EnterPortalAndClear(session, progress))
			{
			case PortalStep.Stop:
				return LoopStep.Stop;
			case PortalStep.Skipped:
				if (result.Refusal == MapRefusal.PortalDug)
				{
					return await HandleRefusal(result);
				}
				break;
			}
		}
		partyWaitStartedAtMs = 0L;
		session.NoteMapCarriedThrough();
		NoteMapFinished();
		await UpkeepBetweenMaps(plugin);
		return LoopStep.Continue;
	}

	private async Task<LoopStep> BuySpareFirst(Plugin plugin)
	{
		if (session.SpareChecked)
		{
			return LoopStep.Continue;
		}
		session.NoteSpareChecked();
		Configuration configuration = plugin.Configuration;
		if (!configuration.MarketSpareFirst)
		{
			return LoopStep.Continue;
		}
		if (session.StopAfterMap || (configuration.RunMapLimit > 0 && session.MapsRun + 2 > configuration.RunMapLimit))
		{
			Diag("Run: a deciphered map is held, and the run ends after it, so no spare is bought.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			return LoopStep.Continue;
		}
		if (HoldsEnabledMap(plugin))
		{
			Diag("Run: a deciphered map is held, and a spare is in the bags already.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			return LoopStep.Continue;
		}
		MapSupplyCheck mapSupplyCheck = new SaddlebagSupplyStep().Check(plugin);
		if (mapSupplyCheck.CanSupply)
		{
			Diag($"Run: a deciphered map is held, and the saddlebag can supply the next one ({mapSupplyCheck.Available} enabled map(s) counted there); no spare is bought.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			return LoopStep.Continue;
		}
		MarketSupplyStep market = new MarketSupplyStep();
		MapSupplyCheck mapSupplyCheck2 = market.Check(plugin);
		if (!mapSupplyCheck2.CanSupply)
		{
			Diag("Run: a deciphered map is held, but no spare can be bought (" + mapSupplyCheck2.Reason.Key + ").", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			return LoopStep.Continue;
		}
		Diag("Run: a deciphered map is held but no spare; buying one before the dig.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
		progress.SetPhase(market.Phase);
		MapSupplyTask task = market.CreateTask();
		await RunWithStatusFrom(task, () => RunCancellable(task, market.TimeoutMs, "supply-spare"));
		if (CancelToken.IsCancellationRequested)
		{
			return LoopStep.Stop;
		}
		Exception fault = task.Fault;
		if (fault != null)
		{
			session.RecordFault(fault, CancelToken);
			return LoopStep.Stop;
		}
		Diag($"Run: the spare purchase ended {task.Answer.Outcome}; on to the held map.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
		return LoopStep.Continue;
	}

	private static bool HoldsEnabledMap(Plugin plugin)
	{
		ReadOnlySpan<OwnedMap> readOnlySpan = MapBag.Read(plugin.Catalog);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (MapTierRules.IsEnabled(plugin.Configuration, readOnlySpan[i].Tier))
			{
				return true;
			}
		}
		return false;
	}

	private async Task<LoopStep> HandleRefusal(MapResult result)
	{
		bool flag = result.Refusal == MapRefusal.PartyNotInArea;
		if (flag)
		{
			flag = await WaitForParty();
		}
		if (flag)
		{
			return LoopStep.Continue;
		}
		if (CancelToken.IsCancellationRequested)
		{
			return LoopStep.Stop;
		}
		Finish(RunEnd.Refused, result.Refusal);
		return LoopStep.Stop;
	}

	private async Task<bool> WaitForParty()
	{
		long tickCount = Environment.TickCount64;
		if (partyWaitStartedAtMs == 0L)
		{
			partyWaitStartedAtMs = tickCount;
			Svc.Chat.Print("[ATM] " + Loc.T(L.Run.ChatPartyWait, 60));
		}
		long num = partyWaitStartedAtMs + 60000;
		if (tickCount >= num)
		{
			Diag($"Run: the party did not gather in the area within {60}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			return false;
		}
		progress.SetPhase(TreasurePhase.Preparing);
		Status = "Waiting for the party to reach the area";
		long shortest = tickCount + 10000;
		int timeoutMs = (int)(Math.Min(num, tickCount + 20000) - tickCount);
		bool flag = await WaitUntilTimed(() => Environment.TickCount64 >= shortest && PartyPresence.AllInZone(), timeoutMs, "party in the area");
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		Diag("Run: trying the dig again (" + (flag ? "the party shows as present" : "still waiting on the party") + ").", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
		return true;
	}

	private async Task<LoopStep> SupplyMap(Plugin plugin)
	{
		await WaitOutHuntDuty();
		if (CancelToken.IsCancellationRequested)
		{
			return LoopStep.Stop;
		}
		RunEnd? runEnd = RunLimits.Reached(session, plugin.Configuration);
		if (runEnd.HasValue)
		{
			RunEnd valueOrDefault = runEnd.GetValueOrDefault();
			Finish(valueOrDefault);
			return LoopStep.Stop;
		}
		IReadOnlyList<IMapSupplyStep> steps = MapSupplyChain.Steps;
		LocString emptyReason = default;
		bool hasReason = false;
		for (int index = 0; index < steps.Count; index++)
		{
			IMapSupplyStep step = steps[index];
			MapSupplyCheck mapSupplyCheck = step.Check(plugin);
			if (!mapSupplyCheck.CanSupply)
			{
				Diag($"Run: the {step.Name} step cannot supply a map ({mapSupplyCheck.Reason.Key}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
				NoteReason(mapSupplyCheck.Reason, ref emptyReason, ref hasReason);
				continue;
			}
			MapSupplyTask mapSupplyTask = await RunSupplyStep(step);
			if (CancelToken.IsCancellationRequested)
			{
				return LoopStep.Stop;
			}
			Exception fault = mapSupplyTask.Fault;
			if (fault != null)
			{
				session.RecordFault(fault, CancelToken);
				return LoopStep.Stop;
			}
			MapSupplyAnswer answer = mapSupplyTask.Answer;
			switch (answer.Outcome)
			{
			case MapSupplyOutcome.Supplied:
				return step.SuppliesHeldMap ? (await AwaitHeldMap(plugin, step)) : LoopStep.Continue;
			case MapSupplyOutcome.Empty:
				NoteReason(answer.Reason, ref emptyReason, ref hasReason);
				continue;
			case MapSupplyOutcome.Failed:
				Finish(RunEnd.SupplyFailed);
				return LoopStep.Stop;
			}
			Warn($"Run: the {step.Name} step did not finish within {step.TimeoutMs / 1000}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			Finish(RunEnd.SupplyFailed);
			return LoopStep.Stop;
		}
		FinishOutOfMaps(emptyReason, hasReason);
		return LoopStep.Stop;
	}

	private async Task<MapSupplyTask> RunSupplyStep(IMapSupplyStep step)
	{
		progress.SetPhase(step.Phase);
		Diag("Run: no map held; the " + step.Name + " step supplies the next one.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
		MapSupplyTask task = step.CreateTask();
		await RunWithStatusFrom(task, () => RunCancellable(task, step.TimeoutMs, "supply-" + step.Name));
		return task;
	}

	private async Task<LoopStep> AwaitHeldMap(Plugin plugin, IMapSupplyStep step)
	{
		TreasureCatalog catalog = plugin.Catalog;
		if (await WaitUntilTimed(() => HeldMapReader.TryRead(catalog, out var _), 3000, "held map after supply", 1))
		{
			return LoopStep.Continue;
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn("Run: the " + step.Name + " step reported a map, but none is held.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			Finish(RunEnd.SupplyFailed);
		}
		return LoopStep.Stop;
	}

	private async Task WaitOutHuntDuty()
	{
		if (DutyWatcher.InContent() && TreasureHuntDirector.IsActive())
		{
			Status = "Waiting for the treasure hunt to wind down";
			Diag("Run: still bound by the treasure hunt's duty; waiting for it to end before the next one.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			if (!(await WaitUntilTimed(() => !DutyWatcher.InContent(), 330000, "hunt duty over")))
			{
				Warn("Run: the treasure hunt's duty did not end; going on anyway.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
			}
		}
	}

	private async Task UpkeepBetweenMaps(Plugin plugin)
	{
		if (!RunLimits.Reached(session, plugin.Configuration).HasValue && MoreToRun(plugin))
		{
			progress.SetPhase(TreasurePhase.Upkeep);
			await RunUpkeep();
		}
	}

	private static bool MoreToRun(Plugin plugin)
	{
		if (!HeldMapReader.TryRead(plugin.Catalog, out var _))
		{
			return MapSupplyChain.Check(plugin).CanSupply;
		}
		return true;
	}

	private static void NoteReason(LocString reason, ref LocString first, ref bool hasReason)
	{
		if (!hasReason && reason.Key != null)
		{
			first = reason;
			hasReason = true;
		}
	}

	private void FinishOutOfMaps(LocString reason, bool hasReason)
	{
		session.Finish(RunEnd.OutOfMaps);
		LogFinish(RunEnd.OutOfMaps);
		string text = (hasReason ? Loc.T(L.Run.ChatOutOfMapsReason, Loc.T(reason)) : Loc.T(L.Run.ChatOutOfMaps));
		Svc.Chat.Print("[ATM] " + text);
	}

	private void Finish(RunEnd end, MapRefusal refusal = MapRefusal.None)
	{
		session.Finish(end, refusal);
		LogFinish(end);
		switch (end)
		{
		case RunEnd.MapLimit:
			Svc.Chat.Print("[ATM] " + Loc.Plural(L.Run.ChatMapLimit, session.MapsRun));
			break;
		case RunEnd.StopAfterMap:
			Svc.Chat.Print("[ATM] " + Loc.Plural(L.Run.ChatStopAfterMapDone, session.MapsRun));
			break;
		case RunEnd.TimeLimit:
			Svc.Chat.Print("[ATM] " + Loc.Plural(L.Run.ChatTimeLimit, Plugin.Instance.Configuration.RunMinuteLimit));
			break;
		case RunEnd.FailureStreak:
			Svc.Chat.PrintError("[ATM] " + Loc.Plural(L.Run.ChatFailureStreak, session.FailedInARow));
			break;
		case RunEnd.KnockedOutTwice:
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatKnockedOutTwice));
			break;
		case RunEnd.Refused:
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatRefused));
			break;
		case RunEnd.SupplyFailed:
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatSupplyFailed));
			break;
		case RunEnd.StillKnockedOut:
		case RunEnd.Faulted:
		case RunEnd.SingleMap:
		case RunEnd.Dungeon:
		case RunEnd.DungeonHandedBack:
			break;
		}
	}

	private void LogFinish(RunEnd end)
	{
		string value = ((session.EndRefusal == MapRefusal.None) ? string.Empty : $" ({session.EndRefusal})");
		Diag($"Run: over, {end}{value}: {session.MapsRun} map(s) run, {session.MapsCompleted} looted, {session.MapsFailed} failed, {session.Gil} gil, {session.MapsBought} bought for {session.GilSpentOnMaps} gil, {session.MapsGathered} gathered, {session.PortalsSeen} portal(s), {session.Elapsed.TotalMinutes:F1} min.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoTreasureRun.cs");
	}
}
