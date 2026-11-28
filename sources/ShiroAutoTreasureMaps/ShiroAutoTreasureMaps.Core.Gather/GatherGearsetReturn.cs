using System;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Game.ClientState.Conditions;
using ECommons;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal static class GatherGearsetReturn
{
	public const int SwitchSettleMs = 10000;

	private const long HeldByTask = long.MaxValue;

	private const int RetryMs = 3000;

	private const long GiveUpMs = 300000L;

	private const int MaxTries = 10;

	private static GearsetReturn? pending;

	private static long giveUpAtMs = long.MaxValue;

	private static long settleUntilMs;

	private static bool seenOnGatherer;

	private static long nextTryAtMs;

	private static int tries;

	public static bool Settling
	{
		get
		{
			GearsetReturn? gearsetReturn = pending;
			if (gearsetReturn.HasValue)
			{
				GearsetReturn valueOrDefault = gearsetReturn.GetValueOrDefault();
				if (giveUpAtMs != long.MaxValue && !seenOnGatherer && Environment.TickCount64 < settleUntilMs)
				{
					return GearsetSwitcher.CurrentClassJobId() != valueOrDefault.GathererClassJobId;
				}
			}
			return false;
		}
	}

	public static GearsetReturn Remember(uint gathererClassJobId)
	{
		GearsetReturn gearsetReturn = (TryGetOwed(out var owed) ? owed with
		{
			GathererClassJobId = gathererClassJobId
		} : new GearsetReturn(GearsetSwitcher.CurrentGearsetIndex(), GearsetSwitcher.CurrentClassJobId(), gathererClassJobId, ECommons.DalamudServices.Svc.PlayerState.ContentId));
		pending = gearsetReturn;
		giveUpAtMs = long.MaxValue;
		return gearsetReturn;
	}

	public static void Done()
	{
		pending = null;
	}

	public static void Release()
	{
		GearsetReturn? gearsetReturn = pending;
		if (gearsetReturn.HasValue)
		{
			long tickCount = Environment.TickCount64;
			giveUpAtMs = tickCount + 300000;
			settleUntilMs = tickCount + 10000;
			seenOnGatherer = false;
			nextTryAtMs = tickCount + 3000;
			tries = 0;
		}
	}

	public static bool TryGetOwed(out GearsetReturn owed)
	{
		owed = default;
		GearsetReturn? gearsetReturn = pending;
		if (gearsetReturn.HasValue)
		{
			GearsetReturn owed2 = gearsetReturn.GetValueOrDefault();
			if (!ECommons.DalamudServices.Svc.ClientState.IsLoggedIn || ECommons.DalamudServices.Svc.PlayerState.ContentId != owed2.ContentId)
			{
				Drop("the character logged out or changed");
				return false;
			}
			uint num = GearsetSwitcher.CurrentClassJobId();
			if (num == 0)
			{
				return false;
			}
			long tickCount = Environment.TickCount64;
			if (num == owed2.GathererClassJobId)
			{
				seenOnGatherer = true;
				if (tickCount >= giveUpAtMs)
				{
					GiveUp(in owed2, $"still on {GearsetSwitcher.ClassJobLabel(num)} {5L} min after the gather");
					return false;
				}
				owed = owed2;
				return true;
			}
			if (giveUpAtMs == long.MaxValue || (!seenOnGatherer && tickCount < settleUntilMs))
			{
				return false;
			}
			Drop((num == owed2.ClassJobId) ? ("back on " + GearsetSwitcher.ClassJobLabel(num)) : ("the player picked " + GearsetSwitcher.ClassJobLabel(num) + " since"));
			return false;
		}
		return false;
	}

	public static bool Ask(in GearsetReturn owed, string reason)
	{
		GatherOps.Close();
		bool flag = GearsetSwitcher.EquipWithoutWaiting(owed.ClassJobId, owed.GearsetIndex);
		RunLog.Info(flag ? $"Gather: asked the game to switch back to {GearsetSwitcher.ClassJobLabel(owed.ClassJobId)} ({reason})" : $"Gather: could not ask to switch back to {GearsetSwitcher.ClassJobLabel(owed.ClassJobId)} yet ({reason})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Gather\\GatherGearsetReturn.cs");
		return flag;
	}

	public static void Tick()
	{
		GearsetReturn? gearsetReturn = pending;
		if (gearsetReturn.HasValue && giveUpAtMs != long.MaxValue && Environment.TickCount64 >= nextTryAtMs && TryGetOwed(out var owed) && !clib.Services.Svc.Automation.Running && Free())
		{
			if (tries >= 10)
			{
				GiveUp(in owed, $"the game refused the switch {10} times");
			}
			else
			{
				tries++;
				nextTryAtMs = Environment.TickCount64 + 3000;
				Ask(in owed, $"retry {tries}/{10}");
			}
		}
	}

	public static void AskBeforeUnload()
	{
		if (TryGetOwed(out var owed))
		{
			if (!Ask(in owed, "plugin unloading"))
			{
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Gather.ReasonSwitchBackFailed));
			}
			pending = null;
		}
	}

	private static bool Free()
	{
		if (ECommons.DalamudServices.Svc.Objects.LocalPlayer != null && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.ExecutingGatheringAction])
		{
			return !GenericHelpers.IsOccupied();
		}
		return false;
	}

	private static void GiveUp(in GearsetReturn owed, string why)
	{
		RunLog.Warning("Gather: gave up switching back to " + GearsetSwitcher.ClassJobLabel(owed.ClassJobId) + ": " + why, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Gather\\GatherGearsetReturn.cs");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Gather.ReasonSwitchBackFailed));
		pending = null;
	}

	private static void Drop(string why)
	{
		RunLog.Info("Gather: the switch back is no longer owed: " + why, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Gather\\GatherGearsetReturn.cs");
		pending = null;
	}
}
