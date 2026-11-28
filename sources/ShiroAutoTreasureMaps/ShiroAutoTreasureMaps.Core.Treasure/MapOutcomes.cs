using System;
using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class MapOutcomes
{
	public static ReadOnlySpan<uint> DigRefusalMessages => new uint[3] { 3762u, 3763u, 3764u };

	public static MapRefusal FromDigMessage(uint logMessageId)
	{
		return logMessageId switch
		{
			3762u => MapRefusal.PartyNotInArea, 
			3763u => MapRefusal.BoundByDuty, 
			3764u => MapRefusal.PartyBoundByDuty, 
			_ => MapRefusal.None, 
		};
	}

	public static bool Final(MapOutcome outcome)
	{
		bool flag = outcome - 6 <= MapOutcome.TimedOut;
		return !flag;
	}

	public static LocString Label(MapOutcome outcome)
	{
		return outcome switch
		{
			MapOutcome.Looted => L.MapRun.OutcomeLooted, 
			MapOutcome.TimedOut => L.MapRun.OutcomeTimedOut, 
			MapOutcome.Died => L.MapRun.OutcomeDied, 
			MapOutcome.DigFailed => L.MapRun.OutcomeDigFailed, 
			MapOutcome.Unreachable => L.MapRun.OutcomeUnreachable, 
			MapOutcome.Refused => L.MapRun.OutcomeRefused, 
			MapOutcome.Cancelled => L.MapRun.OutcomeCancelled, 
			_ => L.MapRun.OutcomeFaulted, 
		};
	}

	public static LocString Cause(in MapResult result)
	{
		if (result.Refusal != MapRefusal.None)
		{
			return Reason(result.Refusal);
		}
		return Label(result.Outcome);
	}

	public static LocString Reason(MapRefusal refusal)
	{
		return refusal switch
		{
			MapRefusal.NotLoggedIn => L.Decipher.NotLoggedIn, 
			MapRefusal.RunActive => L.Decipher.RunActive, 
			MapRefusal.TaskRunning => L.Decipher.TaskRunning, 
			MapRefusal.NeedsPlugins => L.Goto.NeedsPlugins, 
			MapRefusal.NoMap => L.Spot.ChatNone, 
			MapRefusal.Unresolved => L.MapRun.RefusedUnresolved, 
			MapRefusal.PortalMap => L.MapRun.RefusedPortalMap, 
			MapRefusal.Undersea => L.MapRun.RefusedUndersea, 
			MapRefusal.NotUnlocked => L.MapRun.RefusedNotUnlocked, 
			MapRefusal.InDuty => L.MapRun.RefusedInDuty, 
			MapRefusal.PartyNotInArea => L.MapRun.RefusedPartyNotInArea, 
			MapRefusal.BoundByDuty => L.MapRun.RefusedBoundByDuty, 
			MapRefusal.PartyBoundByDuty => L.MapRun.RefusedPartyBoundByDuty, 
			MapRefusal.PortalDug => L.MapRun.RefusedPortalDug, 
			MapRefusal.NotCombatClass => L.MapRun.RefusedNotCombatClass, 
			_ => L.MapRun.RefusedCofferPrompt, 
		};
	}
}
