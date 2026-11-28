namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal enum GearsetSwitchResult : byte
{
	AlreadyOnClass,
	Switched,
	NoGearset,
	InCombat,
	Refused,
	TimedOut,
	Cancelled
}
