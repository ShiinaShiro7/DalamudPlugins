namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal enum AdvanceResult : byte
{
	NextRound,
	Expelled,
	NotReady,
	Failed,
	Cancelled
}
