using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class GearsetSwitcher
{
	public static uint CurrentClassJobId()
	{
		return Svc.Objects.LocalPlayer?.ClassJob.RowId ?? 0;
	}

	public static bool OnGathererClass()
	{
		uint classJobId = CurrentClassJobId();
		return classJobId == 16 || classJobId == 17 || classJobId == 18;
	}

	public static bool OnCombatClass()
	{
		uint classJobId = CurrentClassJobId();
		return classJobId != 0 && classJobId is < 8 or > 18;
	}
}
