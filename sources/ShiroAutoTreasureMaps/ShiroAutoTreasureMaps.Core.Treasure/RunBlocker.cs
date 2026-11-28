namespace ShiroAutoTreasureMaps.Core.Treasure;

internal enum RunBlocker : byte
{
	None,
	NotLoggedIn,
	NeedsPlugins,
	TaskRunning,
	NotCombatClass,
	HeldMap,
	NoMaps
}
