namespace ShiroAutoTreasureMaps.Core.Tasks;

internal enum RunEnd : byte
{
	Stopped,
	OutOfMaps,
	MapLimit,
	TimeLimit,
	FailureStreak,
	KnockedOutTwice,
	Refused,
	SupplyFailed,
	StillKnockedOut,
	Faulted,
	SingleMap,
	Dungeon,
	DungeonHandedBack,
	StopAfterMap
}
