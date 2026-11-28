using ShiroAutoTreasureMaps.Core.Localization;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct RunCheck(RunBlocker Blocker, LocString Reason, int Available)
{
	public bool CanStart => Blocker == RunBlocker.None;
}
