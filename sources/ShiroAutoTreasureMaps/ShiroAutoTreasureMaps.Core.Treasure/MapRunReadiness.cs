using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class MapRunReadiness
{
	public static MapRefusal Blocker(Plugin plugin)
	{
		TreasureTier tier;
		DigSpot spot;
		return Blocker(plugin.Catalog, plugin.Controller.SessionSnapshot != null, out tier, out spot);
	}

	public static MapRefusal Blocker(TreasureCatalog catalog, bool runActive, out TreasureTier tier, out DigSpot spot)
	{
		tier = default;
		spot = default;
		if (!ECommons.DalamudServices.Svc.ClientState.IsLoggedIn || ECommons.DalamudServices.Svc.Objects.LocalPlayer == null)
		{
			return MapRefusal.NotLoggedIn;
		}
		if (runActive)
		{
			return MapRefusal.RunActive;
		}
		if (clib.Services.Svc.Automation.CurrentTask != null)
		{
			return MapRefusal.TaskRunning;
		}
		if (!ExternalPlugins.AllRequiredInstalled())
		{
			return MapRefusal.NeedsPlugins;
		}
		return MapBlocker(catalog, out tier, out spot);
	}

	public static MapRefusal MapBlocker(TreasureCatalog catalog, out TreasureTier tier, out DigSpot spot)
	{
		HeldMap held;
		switch (HeldSpot.Read(catalog, out held, out tier, out spot))
		{
		case HeldSpotState.None:
			return MapRefusal.NoMap;
		case HeldSpotState.Unresolved:
			return MapRefusal.Unresolved;
		default:
			if (tier.HasPortal && HeldMapReader.KeyItemInSlot() == tier.PortalKeyItemId)
			{
				return MapRefusal.PortalMap;
			}
			if (tier.Undersea)
			{
				return MapRefusal.Undersea;
			}
			if (!DigOps.Unlocked())
			{
				return MapRefusal.NotUnlocked;
			}
			if (!GearsetSwitcher.OnCombatClass())
			{
				return MapRefusal.NotCombatClass;
			}
			if (!DutyWatcher.InContent() || TreasureHuntDirector.IsActive())
			{
				return MapRefusal.None;
			}
			return MapRefusal.InDuty;
		}
	}
}
