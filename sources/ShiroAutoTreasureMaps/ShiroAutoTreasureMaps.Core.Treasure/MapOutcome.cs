namespace ShiroAutoTreasureMaps.Core.Treasure;

internal enum MapOutcome : byte
{
	Looted,
	TimedOut,
	Died,
	DigFailed,
	Unreachable,
	Refused,
	Cancelled,
	Faulted
}
