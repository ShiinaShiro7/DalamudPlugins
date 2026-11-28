using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal static class RunEnds
{
	public static bool MetStopCondition(RunEnd end)
	{
		switch (end)
		{
		case RunEnd.OutOfMaps:
		case RunEnd.MapLimit:
		case RunEnd.TimeLimit:
		case RunEnd.FailureStreak:
		case RunEnd.KnockedOutTwice:
		case RunEnd.SingleMap:
		case RunEnd.Dungeon:
		case RunEnd.StopAfterMap:
			return true;
		default:
			return false;
		}
	}

	public static bool Succeeded(RunEnd end)
	{
		bool flag = MetStopCondition(end);
		if (flag)
		{
			bool flag2 = end - 4 <= RunEnd.OutOfMaps;
			flag = !flag2;
		}
		return flag;
	}

	public static LocString Label(RunEnd end)
	{
		return end switch
		{
			RunEnd.OutOfMaps => L.Run.EndOutOfMaps, 
			RunEnd.MapLimit => L.Run.EndMapLimit, 
			RunEnd.TimeLimit => L.Run.EndTimeLimit, 
			RunEnd.FailureStreak => L.Run.EndFailureStreak, 
			RunEnd.KnockedOutTwice => L.Run.EndKnockedOutTwice, 
			RunEnd.Refused => L.Run.EndRefused, 
			RunEnd.SupplyFailed => L.Run.EndSupplyFailed, 
			RunEnd.StillKnockedOut => L.Run.EndStillKnockedOut, 
			RunEnd.Faulted => L.Run.EndFaulted, 
			RunEnd.SingleMap => L.Run.EndSingleMap, 
			RunEnd.Dungeon => L.Run.EndDungeon, 
			RunEnd.DungeonHandedBack => L.Run.EndDungeonHandedBack, 
			RunEnd.StopAfterMap => L.Run.EndStopAfterMap, 
			_ => L.Run.EndStopped, 
		};
	}
}
