using System;
using System.Collections.Generic;
using Dalamud.Plugin;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.External;

public static class ExternalPlugins
{
	private static readonly ExternalPlugin[] all = new ExternalPlugin[3]
	{
		ExternalPlugin.Vnavmesh,
		ExternalPlugin.BossMod,
		ExternalPlugin.Lifestream
	};

	public static readonly IReadOnlyDictionary<ExternalPlugin, ExternalPluginInfo> Catalog = new Dictionary<ExternalPlugin, ExternalPluginInfo>
	{
		[ExternalPlugin.Vnavmesh] = new ExternalPluginInfo("vnavmesh", "vnavmesh", "https://puni.sh/api/repository/veyn", "Pathfinding, flying, and movement to each dig spot.", Required: true),
		[ExternalPlugin.BossMod] = new ExternalPluginInfo("BossMod", "BossMod", "https://puni.sh/api/repository/veyn", "Auto-rotation, targeting, and dodging while fighting coffer guards.", Required: true, new string[1] { "BossModReborn" }),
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
