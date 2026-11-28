using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Windows;

internal static class TreasureLauncher
{
	private static CachedText sublabel;

	public static void Start()
	{
		Plugin.Instance.Controller.Start();
	}

	public static string Sublabel(in RunCheck check)
	{
		return sublabel.Get(check.Available, (long key) => Loc.Plural(L.Treasure.StartMaps, (int)key));
	}

	public static string Reason(in RunCheck check)
	{
		return check.Blocker switch
		{
			RunBlocker.NeedsPlugins => Loc.T(L.Treasure.ReasonInstall), 
			RunBlocker.NoMaps => Loc.T(L.Treasure.ReasonNoMaps), 
			RunBlocker.HeldMap => Loc.T(L.Treasure.ReasonHeldMap), 
			_ => Loc.T(L.Treasure.ReasonNotReady), 
		};
	}
}
