using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Supply;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class RunReadiness
{
	private const int HeldMapCount = 1;

	public static RunCheck Check(Plugin plugin)
	{
		if (!ECommons.DalamudServices.Svc.ClientState.IsLoggedIn || ECommons.DalamudServices.Svc.Objects.LocalPlayer == null)
		{
			return new RunCheck(RunBlocker.NotLoggedIn, L.Decipher.NotLoggedIn, 0);
		}
		if (!ExternalPlugins.AllRequiredInstalled())
		{
			return new RunCheck(RunBlocker.NeedsPlugins, L.Treasure.DetailSetupNeeded, 0);
		}
		if (clib.Services.Svc.Automation.CurrentTask != null)
		{
			return new RunCheck(RunBlocker.TaskRunning, L.Decipher.TaskRunning, 0);
		}
		if (!GearsetSwitcher.OnCombatClass())
		{
			return new RunCheck(RunBlocker.NotCombatClass, L.MapRun.RefusedNotCombatClass, 0);
		}
		MapSupplyCheck mapSupplyCheck = MapSupplyChain.Check(plugin);
		if (!HeldMapReader.TryRead(plugin.Catalog, out var _))
		{
			if (!mapSupplyCheck.CanSupply)
			{
				return new RunCheck(RunBlocker.NoMaps, mapSupplyCheck.Reason, 0);
			}
			return new RunCheck(RunBlocker.None, default, mapSupplyCheck.Available);
		}
		MapRefusal mapRefusal = MapRunReadiness.MapBlocker(plugin.Catalog, out var _, out var _);
		if (mapRefusal != MapRefusal.None)
		{
			return new RunCheck(RunBlocker.HeldMap, MapOutcomes.Reason(mapRefusal), 0);
		}
		return new RunCheck(RunBlocker.None, default, 1 + mapSupplyCheck.Available);
	}
}
