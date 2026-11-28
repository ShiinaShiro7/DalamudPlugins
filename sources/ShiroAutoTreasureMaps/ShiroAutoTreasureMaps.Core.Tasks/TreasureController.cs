using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class TreasureController
{
	private const int SessionSampleIntervalMs = 1000;

	private readonly TreasureProgress progress = new TreasureProgress();

	private TreasureSession? session;

	private Func<TreasureSession, AutoCommon>? runTaskFactory;

	private AutoCommon? currentTask;

	private long nextSessionSampleAtMs;

	private const int MaxFaultResumes = 3;

	private const int MaxFaultResumesPerRun = 6;

	private const long FaultResumeWindowMs = 300000L;

	private int faultResumeCount;

	private int runFaultResumeCount;

	private long faultWindowStartedAtMs;

	public bool Running
	{
		get
		{
			if (!clib.Services.Svc.Automation.Running)
			{
				return Paused;
			}
			return true;
		}
	}

	public string Status => PauseReason switch
	{
		PauseReason.InContent => "Paused while you are in content", 
		PauseReason.Manual => "Paused", 
		_ => clib.Services.Svc.Automation.CurrentTask?.Status ?? "Idle", 
	};

	public TreasurePhase Phase => progress.Phase;

	public TreasureProgress Progress => progress;

	public TreasureSession? SessionSnapshot => session;

	public bool WorkModeActive { get; private set; }

	public bool CanStopAfterMap
	{
		get
		{
			TreasureSession treasureSession = session;
			if (treasureSession != null && treasureSession.ManyMaps)
			{
				return !treasureSession.EndedBy.HasValue;
			}
			return false;
		}
	}

	public bool StopAfterMap => session?.StopAfterMap ?? false;

	public PauseReason PauseReason { get; private set; }

	public bool Paused => PauseReason != PauseReason.None;

	public bool CanPause
	{
		get
		{
			bool flag = session != null;
			if (flag)
			{
				TreasurePhase phase = Phase;
				bool flag2 = ((phase == TreasurePhase.Idle || (uint)(phase - 10) <= 1u) ? true : false);
				flag = !flag2;
			}
			return flag;
		}
	}

	public void ToggleStopAfterMap()
	{
		if (session == null || session.EndedBy.HasValue)
		{
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Run.ChatNothingToStop));
			return;
		}
		if (!CanStopAfterMap)
		{
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Run.ChatStopAfterMapSingle));
			return;
		}
		session.ToggleStopAfterMap();
		Diag(session.StopAfterMap ? "Stop after this map requested." : "Stop after this map taken back.");
		string text = (session.StopAfterMap ? Loc.Plural(L.Run.ChatStopAfterMapOn, session.MapsRun) : Loc.T(L.Run.ChatStopAfterMapOff));
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + text);
	}

	private static void Diag(string message)
	{
		RunLog.Info(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\TreasureController.cs");
	}

	public void Start()
	{
		if (session != null)
		{
			Diag("Start ignored: a run is already going.");
		}
		else
		{
			if (!RequiredPluginsReady())
			{
				return;
			}
			RunCheck runCheck = RunReadiness.Check(Plugin.Instance);
			if (!runCheck.CanStart)
			{
				Diag($"Start refused: {runCheck.Blocker}.");
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatCannotStart, Loc.T(runCheck.Reason)));
				return;
			}
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.Plural(L.Run.ChatStarted, runCheck.Available));
			if (Plugin.Instance.Configuration.GatherDailyMap)
			{
				MapAllowance.Request("run start");
			}
			BeginRun(new TreasureSession
			{
				ManyMaps = true
			}, (TreasureSession owningSession) => new AutoTreasureRun(owningSession, progress), $"maps until a stop condition, {runCheck.Available} to go");
		}
	}

	public void StartHeldMap()
	{
		if (Running)
		{
			Diag("Map run ignored: a run is already going.");
		}
		else if (RequiredPluginsReady())
		{
			BeginRun(new TreasureSession(), (TreasureSession owningSession) => new AutoMapRun(owningSession, progress), "the held map");
		}
	}

	public void StartDungeon()
	{
		if (Running)
		{
			Diag("Dungeon run ignored: a run is already going.");
		}
		else if (RequiredPluginsReady() && AutoDungeonRun.CanStart())
		{
			BeginRun(new TreasureSession(), (TreasureSession owningSession) => new AutoDungeonRun(owningSession, progress), "the treasure dungeon");
		}
	}

	public void StartWork()
	{
		if (session != null)
		{
			Diag("Work start ignored: a run is already going.");
			return;
		}
		if (!RequiredPluginsReady())
		{
			return;
		}
		RunCheck runCheck = RunReadiness.Check(Plugin.Instance);
		if (!runCheck.CanStart)
		{
			Diag($"Work start refused: {runCheck.Blocker}.");
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatCannotStart, Loc.T(runCheck.Reason)));
			return;
		}
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Work.ChatStarted));
		WorkModeActive = true;
		BeginRun(new TreasureSession
		{
			ManyMaps = true
		}, (TreasureSession owningSession) => new AutoWorkRun(owningSession, progress, Plugin.Instance.WorkWatcher), "work spots from party chat");
	}

	public void Stop(bool travelBack = false)
	{
		TreasureSession treasureSession = session;
		bool paused = Paused;
		bool running = clib.Services.Svc.Automation.Running;
		treasureSession?.MarkStopped();
		currentTask = null;
		PauseReason = PauseReason.None;
		clib.Services.Svc.Automation.Stop();
		LootCleanup.Clear();
		if ((treasureSession != null) | running)
		{
			ReleaseHelpers();
		}
		FinalizeRun(treasureSession, !paused);
		ClearRun();
		if (treasureSession != null)
		{
			Diag("Stop requested; session cleared.");
			if (travelBack)
			{
				TryTravelBack(treasureSession, () =>
				{
				});
			}
		}
	}

	public void Tick()
	{
		if (session != null && !session.Recorded && !Paused)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount >= nextSessionSampleAtMs)
			{
				nextSessionSampleAtMs = tickCount + 1000;
				session.Sample();
			}
		}
	}

	private static bool RequiredPluginsReady()
	{
		if (ExternalPlugins.AllRequiredInstalled())
		{
			return true;
		}
		string text = ExternalPlugins.MissingRequiredNames();
		Diag("Start aborted: required plugins missing (" + text + ").");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] Cannot start: install all required plugins first (" + text + ").");
		return false;
	}

	private void BeginRun(TreasureSession newSession, Func<TreasureSession, AutoCommon> taskFactory, string plan)
	{
		PauseReason = PauseReason.None;
		ResetFaultBudget();
		session = newSession;
		runTaskFactory = taskFactory;
		Diag($"Run starting: {plan}, job {newSession.JobAbbreviation}.");
		NavmeshSettings.WarnIfInputCancelsMovement();
		StartRun(newSession);
	}

	private void StartRun(TreasureSession owningSession)
	{
		progress.Reset();
		progress.SetPhase(TreasurePhase.Preparing);
		RunTask(runTaskFactory(owningSession), () =>
		{
			OnRunEnded(owningSession);
		});
	}

	private bool CanRestart()
	{
		return runTaskFactory != null;
	}

	private void RunTask(AutoCommon task, Action onCompleted)
	{
		currentTask = task;
		clib.Services.Svc.Automation.Start(task, () =>
		{
			ECommons.DalamudServices.Svc.Framework.RunOnFrameworkThread(() =>
			{
				HandOff(task, onCompleted);
			});
		});
	}

	private void HandOff(AutoCommon task, Action onCompleted)
	{
		if (currentTask != task)
		{
			Diag(task.GetType().Name + " finished but is no longer the current task (stopped, paused, or superseded); skipping hand-off.");
			return;
		}
		currentTask = null;
		onCompleted();
	}

	private void ClearRun()
	{
		session = null;
		runTaskFactory = null;
		progress.Reset();
		WorkModeActive = false;
	}

	private static void ReleaseHelpers()
	{
		BossModIPC.Instance.ClearActive();
		BossModIPC.Instance.ReleaseMovement();
		NavmeshIPC.Instance.Stop();
	}

	public void Pause(PauseReason reason)
	{
		if (reason == PauseReason.None)
		{
			return;
		}
		if (Paused)
		{
			if (reason == PauseReason.Manual && PauseReason == PauseReason.InContent)
			{
				PauseReason = PauseReason.Manual;
				Diag("Auto-pause promoted to a manual pause; leaving content will no longer resume.");
			}
			return;
		}
		if (!CanPause)
		{
			if (reason == PauseReason.Manual)
			{
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] Nothing to pause.");
			}
			return;
		}
		TreasureSession treasureSession = session;
		PauseReason = reason;
		MapInProgress activeMap = treasureSession.ActiveMap;
		if (activeMap != null && activeMap.CofferOpened)
		{
			activeMap.CleanupBlocked = true;
		}
		DungeonInProgress activeDungeon = treasureSession.ActiveDungeon;
		if (activeDungeon != null)
		{
			activeDungeon.CleanupBlocked = true;
		}
		progress.SetPhase(TreasurePhase.Paused);
		treasureSession.Sample();
		treasureSession.BeginPause();
		currentTask = null;
		clib.Services.Svc.Automation.Stop();
		ReleaseHelpers();
		Diag($"Run paused ({reason}); session kept at {treasureSession.MapsCompleted} maps.");
		ECommons.DalamudServices.Svc.Chat.Print((reason == PauseReason.InContent) ? "[ATM] Paused: you are in instanced content. The run resumes once you are back outside." : "[ATM] Paused. Your run and session stats are kept until you resume or stop.");
	}

	public void Resume()
	{
		if (Paused)
		{
			TreasureSession treasureSession = session;
			if (treasureSession == null || !CanRestart())
			{
				Diag("Resume requested with no session or nothing to resume; stopping instead.");
				Stop();
				return;
			}
			PauseReason = PauseReason.None;
			treasureSession.EndPause();
			Diag("Resuming the run.");
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] Resuming the run.");
			StartRun(treasureSession);
		}
	}

	public void TogglePause()
	{
		if (Paused)
		{
			Resume();
		}
		else
		{
			Pause(PauseReason.Manual);
		}
	}

	private void OnRunEnded(TreasureSession owningSession)
	{
		bool flag = session == owningSession && owningSession.EndedWithFault;
		if (!flag || owningSession.CompletedByStopCondition || !TryAutoResumeAfterFault(owningSession))
		{
			if (flag)
			{
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] The run stopped on an unexpected error. The log has the details.");
			}
			EndRun(owningSession);
		}
	}

	private void EndRun(TreasureSession owningSession)
	{
		FinalizeRun(owningSession, sample: true);
		if (session != owningSession)
		{
			Diag("A run that is no longer live ended; it was recorded and the current run is left alone.");
		}
		else if (NeedsFinalCleanup(owningSession))
		{
			Diag($"Run ended by its stop condition; discarding {LootCleanup.Pending.Count} kinds of noted loot before anything else.");
			progress.SetPhase(TreasurePhase.Finishing);
			RunTask(new AutoFinalCleanup(), () =>
			{
				LootCleanup.Clear();
				FinishEnding(owningSession);
			});
		}
		else
		{
			LootCleanup.Clear();
			FinishEnding(owningSession);
		}
	}

	private void FinishEnding(TreasureSession owningSession)
	{
		if (!TryRunAfterAction(owningSession) && !TryTravelBack(owningSession, ClearRun))
		{
			ClearRun();
		}
	}

	private bool TryTravelBack(TreasureSession ending, Action onDone)
	{
		if (ending.EndedWithFault || ending.StartWorldId == 0 || Worlds.Current == 0 || Worlds.Current == ending.StartWorldId)
		{
			return false;
		}
		Diag($"Run ended on {Worlds.NameOf(Worlds.Current)}; travelling back to {Worlds.NameOf(ending.StartWorldId)}, where it started.");
		progress.SetPhase(TreasurePhase.Finishing);
		RunTask(new AutoReturnToWorld(ending.StartWorldId), () =>
		{
			Diag("The trip back to the starting world finished.");
			onDone();
		});
		return true;
	}

	private static bool NeedsFinalCleanup(TreasureSession ending)
	{
		if (ending.CompletedByStopCondition && !ending.EndedWithFault && Plugin.Instance.Configuration.AutoDiscard)
		{
			return LootCleanup.HasPending;
		}
		return false;
	}

	private bool TryRunAfterAction(TreasureSession ending)
	{
		if (ending.AfterActionDispatched)
		{
			return false;
		}
		if (!ending.CompletedByStopCondition || ending.EndedWithFault)
		{
			Diag($"Run ended without meeting its stop condition (fault {ending.EndedWithFault}); no after-run action.");
			return false;
		}
		ending.AfterActionDispatched = true;
		Configuration configuration = Plugin.Instance.Configuration;
		AfterRunAction action = configuration.AfterRun;
		RunEnd? endedBy = ending.EndedBy;
		string text;
		if (endedBy.HasValue)
		{
			RunEnd valueOrDefault = endedBy.GetValueOrDefault();
			if (RunEnds.Succeeded(valueOrDefault))
			{
				text = configuration.PostRunCommands;
				goto IL_00b1;
			}
		}
		text = string.Empty;
		goto IL_00b1;
		IL_00b1:
		string postRunCommands = text;
		if (action == AfterRunAction.StayLoggedIn && string.IsNullOrWhiteSpace(postRunCommands))
		{
			Diag("Run completed by its stop condition; the after-run action is StayLoggedIn and no chat commands are set, nothing to do.");
			return false;
		}
		if (ending.DidNothing)
		{
			Diag($"Run ended by its stop condition without doing any work; skipping chat commands and after-run action {action}.");
			return false;
		}
		if (action == AfterRunAction.StayLoggedIn && TryTravelBack(ending, () =>
		{
			StartAfterRunTask(action, postRunCommands);
		}))
		{
			return true;
		}
		StartAfterRunTask(action, postRunCommands);
		return true;
	}

	private void StartAfterRunTask(AfterRunAction action, string postRunCommands)
	{
		Diag($"Run completed by its stop condition; starting chat commands and after-run action {action}.");
		progress.SetPhase(TreasurePhase.Finishing);
		AutoCommon task = ((action == AfterRunAction.ReturnToInn) ? ((AutoCommon)new AutoReturnToInn(postRunCommands)) : ((AutoCommon)new AutoAfterRun(action, postRunCommands)));
		RunTask(task, () =>
		{
			Diag($"After-run action {action} finished.");
			ClearRun();
		});
	}

	private void FinalizeRun(TreasureSession? ending, bool sample)
	{
		if (ending == null || ending.Recorded)
		{
			return;
		}
		ending.Recorded = true;
		ending.End();
		try
		{
			if (sample)
			{
				ending.Sample();
			}
			if (ending.DidNothing)
			{
				Diag("Run did no work; nothing recorded to history.");
				return;
			}
			RunRecord runRecord = new RunRecord
			{
				StartedAtUtc = ending.StartedAt,
				EndedAtUtc = DateTime.UtcNow,
				DurationSeconds = ending.Elapsed.TotalSeconds,
				MapsCompleted = ending.MapsCompleted,
				MapsRun = ending.MapsRun,
				MapsTimedOut = ending.MapsTimedOut,
				MapsKnockedOut = ending.MapsKnockedOut,
				MapsDigFailed = ending.MapsDigFailed,
				MapsUnreachable = ending.MapsUnreachable,
				MapsFaulted = ending.MapsFaulted,
				PortalsSeen = ending.PortalsSeen,
				DungeonsRun = ending.DungeonsRun,
				DungeonsCleared = ending.DungeonsCleared,
				Gil = ending.Gil,
				ItemsGained = ending.ItemsGained,
				Tomestones = ending.Tomestones,
				MapsBought = ending.MapsBought,
				GilSpentOnMaps = ending.GilSpentOnMaps,
				MapsGathered = ending.MapsGathered,
				NotableItems = ((ending.NotableItems.Count == 0) ? null : new Dictionary<uint, int>(ending.NotableItems)),
				Tallies = ((ending.Tallies.Count == 0) ? null : MapTally.Copy(ending.Tallies)),
				EndedBy = (RunEnd)(((int?)ending.EndedBy) ?? (ending.EndedWithFault ? 9 : 0)),
				Refusal = ending.EndRefusal,
				JobAbbreviation = ending.JobAbbreviation
			};
			Plugin.Instance.History.Append(runRecord);
			Diag($"Run recorded to history: {runRecord.MapsRun} maps run, {runRecord.MapsCompleted} looted, {runRecord.Gil} gil, {runRecord.MapsBought} bought for {runRecord.GilSpentOnMaps} gil, ended {runRecord.EndedBy}, over {runRecord.Duration} as {runRecord.JobAbbreviation}.");
		}
		catch (Exception ex)
		{
			Diag("FinalizeRun failed to record history: " + ex.Message);
		}
	}

	private void ResetFaultBudget()
	{
		faultResumeCount = 0;
		runFaultResumeCount = 0;
		faultWindowStartedAtMs = 0L;
	}

	private bool TryAutoResumeAfterFault(TreasureSession owningSession)
	{
		if (!Plugin.Instance.Configuration.AutoResumeOnFault)
		{
			Diag("Run task faulted and auto-resume on fault is off; the run ends.");
			return false;
		}
		if (!CanRestart())
		{
			Diag("Run task faulted with nothing to resume; the run ends.");
			return false;
		}
		if (runFaultResumeCount >= 6)
		{
			Diag($"Run task faulted after {runFaultResumeCount} restarts in this run; not resuming. The run ends.");
			return false;
		}
		long tickCount = Environment.TickCount64;
		if (tickCount - faultWindowStartedAtMs > 300000)
		{
			faultResumeCount = 0;
			faultWindowStartedAtMs = tickCount;
		}
		if (faultResumeCount >= 3)
		{
			Diag($"Run task faulted {faultResumeCount} times within {5L} minutes; not resuming. The run ends.");
			return false;
		}
		faultResumeCount++;
		runFaultResumeCount++;
		owningSession.ClearFault();
		Diag($"Run task ended on an unexpected fault; auto-resuming (resume {faultResumeCount}/{3} in this {5L} minute window, {runFaultResumeCount}/{6} in this run).");
		ECommons.DalamudServices.Svc.Chat.Print($"{"[ATM]"} The run stopped on an unexpected error; restarting it ({faultResumeCount}/{3}).");
		StartRun(owningSession);
		return true;
	}
}
