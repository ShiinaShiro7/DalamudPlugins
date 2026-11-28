using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonOutcomes
{
	public static bool Final(DungeonOutcome outcome)
	{
		bool flag = outcome - 6 <= DungeonOutcome.Expelled;
		return !flag;
	}

	public static LocString Label(DungeonOutcome outcome)
	{
		return outcome switch
		{
			DungeonOutcome.Cleared => L.Dungeon.OutcomeCleared, 
			DungeonOutcome.Expelled => L.Dungeon.OutcomeExpelled, 
			DungeonOutcome.Died => L.Dungeon.OutcomeDied, 
			DungeonOutcome.Left => L.Dungeon.OutcomeLeft, 
			DungeonOutcome.Stuck => L.Dungeon.OutcomeStuck, 
			DungeonOutcome.InParty => L.Dungeon.OutcomeInParty, 
			DungeonOutcome.Faulted => L.MapRun.OutcomeFaulted, 
			_ => L.MapRun.OutcomeCancelled, 
		};
	}
}
