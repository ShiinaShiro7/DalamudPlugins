using System;
using System.Collections.Generic;
using Dalamud.Plugin;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.External;

public static class ExternalPlugins
{
	private static readonly ExternalPlugin[] all = new ExternalPlugin[4]
	{
		ExternalPlugin.Vnavmesh,
		ExternalPlugin.BossMod,
		ExternalPlugin.RotationSolver,
		ExternalPlugin.Lifestream
	};

	public static readonly IReadOnlyDictionary<ExternalPlugin, ExternalPluginInfo> Catalog = new Dictionary<ExternalPlugin, ExternalPluginInfo>
	{
		[ExternalPlugin.Vnavmesh] = new ExternalPluginInfo("vnavmesh", "vnavmesh", "https://puni.sh/api/repository/veyn", "Pathfinding, flying, and movement to each dig spot.", Required: true),
		[ExternalPlugin.BossMod] = new ExternalPluginInfo("BossModReborn", "BossMod Reborn", "https://raw.githubusercontent.com/FFXIV-CombatReborn/CombatRebornRepo/main/pluginmaster.json", "Movement, positioning, and boss-module avoidance during fights; targeting is controlled by this plugin.", Required: true),
		[ExternalPlugin.RotationSolver] = new ExternalPluginInfo("RotationSolver", "Rotation Solver Reborn", "https://raw.githubusercontent.com/FFXIV-CombatReborn/CombatRebornRepo/main/pluginmaster.json", "Damage rotation in Henched mode against the target chosen by this plugin.", Required: true),
		[ExternalPlugin.Lifestream] = new ExternalPluginInfo("Lifestream", "Lifestream", "https://github.com/NightmareXIV/MyDalamudPlugins/raw/main/pluginmaster.json", "World visits, to buy maps on the cheapest world of the data centre.", Required: false)
	};

	public static IReadOnlyList<ExternalPlugin> All => all;

	public static bool IsInstalled(ExternalPlugin plugin)
	{
		ExternalPluginInfo externalPluginInfo = Catalog[plugin];
		foreach (IExposedPlugin installedPlugin in Svc.PluginInterface.InstalledPlugins)
		{
			if (installedPlugin.IsLoaded)
			{
				if (installedPlugin.InternalName == externalPluginInfo.InternalName)
				{
					return true;
				}
				if (externalPluginInfo.Aliases != null && Array.IndexOf(externalPluginInfo.Aliases, installedPlugin.InternalName) >= 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool AllRequiredInstalled()
	{
		for (int i = 0; i < all.Length; i++)
		{
			if (Catalog[all[i]].Required && !IsInstalled(all[i]))
			{
				return false;
			}
		}
		return true;
	}

	public static string MissingRequiredNames()
	{
		List<string> list = new List<string>(all.Length);
		for (int i = 0; i < all.Length; i++)
		{
			ExternalPluginInfo externalPluginInfo = Catalog[all[i]];
			if (externalPluginInfo.Required && !IsInstalled(all[i]))
			{
				list.Add(externalPluginInfo.DisplayName);
			}
		}
		return string.Join(", ", list);
	}
}
