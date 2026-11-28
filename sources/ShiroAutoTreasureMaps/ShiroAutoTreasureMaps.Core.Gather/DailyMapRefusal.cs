namespace ShiroAutoTreasureMaps.Core.Gather;

internal enum DailyMapRefusal : byte
{
	None,
	Off,
	AllowanceUnknown,
	AllowanceNotYet,
	NoGearset,
	NoMinerGearset,
	NoBotanistGearset,
	NoEnabledTier,
	LevelTooLow,
	AlreadyHeld,
	NoReturnGearset
}
