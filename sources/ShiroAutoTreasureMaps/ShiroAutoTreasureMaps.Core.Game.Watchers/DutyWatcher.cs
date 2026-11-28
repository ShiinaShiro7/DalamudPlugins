using System;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Game.Watchers;

internal sealed class DutyWatcher : IDisposable
{
	private enum HuntDuty : byte
	{
		None,
		MapStep,
		Director,
		Dungeon
	}

	private const int ResumeSettleMs = 5000;

	private const int DungeonEntryHoldMs = 60000;

	private static long dungeonEntryHeldUntilMs;

	private long leftContentAtMs;

	private HuntDuty loggedHuntDuty;

	internal static int ZoneEntry { get; private set; } = 1;

	public DutyWatcher()
	{
		Svc.Framework.Update += OnUpdate;
		Svc.ClientState.TerritoryChanged += OnTerritoryChanged;
	}

	public void Dispose()
	{
		Svc.Framework.Update -= OnUpdate;
		Svc.ClientState.TerritoryChanged -= OnTerritoryChanged;
	}

	private static void OnTerritoryChanged(uint _)
	{
		ZoneEntry++;
	}

	private void OnUpdate(IFramework _)
	{
		TreasureController controller = Plugin.Instance.Controller;
		if (InContent())
		{
			leftContentAtMs = 0L;
			if (Plugin.Instance.Configuration.AutoPauseInContent && controller.SessionSnapshot != null && !HuntHoldsTheDuty(controller))
			{
				controller.Pause(PauseReason.InContent);
			}
			return;
		}
		loggedHuntDuty = HuntDuty.None;
		if (controller.PauseReason == PauseReason.InContent)
		{
			if (Svc.Objects.LocalPlayer == null || Svc.Condition[ConditionFlag.BetweenAreas] || Svc.Condition[ConditionFlag.BetweenAreas51])
			{
				leftContentAtMs = 0L;
			}
			else if (leftContentAtMs == 0L)
			{
				leftContentAtMs = Environment.TickCount64;
			}
			else if (Environment.TickCount64 - leftContentAtMs >= 5000)
			{
				leftContentAtMs = 0L;
				controller.Resume();
			}
		}
	}

	private bool HuntHoldsTheDuty(TreasureController controller)
	{
		TreasureProgress progress = controller.Progress;
		bool flag = progress.HasMap && Svc.ClientState.TerritoryType == progress.Spot.TerritoryId;
		TreasureSession sessionSnapshot = controller.SessionSnapshot;
		HuntDuty huntDuty;
		if (controller.WorkModeActive || (sessionSnapshot != null && sessionSnapshot.InOwnDungeon && DungeonRegistry.IsDungeon(Svc.ClientState.TerritoryType)) || Environment.TickCount64 < dungeonEntryHeldUntilMs)
		{
			huntDuty = HuntDuty.Dungeon;
		}
		else
		{
			bool flag2 = flag;
			if (flag2)
			{
				TreasurePhase phase = controller.Phase;
				bool flag3 = (uint)(phase - 5) <= 3u;
				flag2 = flag3;
			}
			huntDuty = (flag2 ? HuntDuty.MapStep : (TreasureHuntDirector.IsActive() ? HuntDuty.Director : HuntDuty.None));
		}
		HuntDuty huntDuty2 = huntDuty;
		if (huntDuty2 != HuntDuty.None && huntDuty2 != loggedHuntDuty)
		{
			RunLog.Info(huntDuty2 switch
			{
				HuntDuty.MapStep => $"Duty: bound by duty during the map run's {controller.Phase} step; not pausing.", 
				HuntDuty.Dungeon => "Duty: bound by duty in a treasure dungeon the run clears; not pausing.", 
				_ => "Duty: bound by duty while the treasure hunt director runs; not pausing.", 
			}, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\DutyWatcher.cs");
		}
		loggedHuntDuty = huntDuty2;
		return huntDuty2 != HuntDuty.None;
	}

	internal static void HoldForDungeonEntry()
	{
		dungeonEntryHeldUntilMs = Environment.TickCount64 + 60000;
	}

	internal static void ReleaseDungeonEntryHold()
	{
		dungeonEntryHeldUntilMs = 0L;
	}

	internal static bool InContent()
	{
		if (!Svc.Condition[ConditionFlag.BoundByDuty] && !Svc.Condition[ConditionFlag.BoundByDuty56])
		{
			return Svc.Condition[ConditionFlag.BoundByDuty95];
		}
		return true;
	}
}
