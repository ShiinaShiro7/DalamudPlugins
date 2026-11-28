using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ECommons.Reflection;

namespace ShiroAutoTreasureMaps.Core.External;

public static class PluginInstaller
{
	private static readonly HashSet<ExternalPlugin> InFlight = new HashSet<ExternalPlugin>();

	public static bool IsInstalling(ExternalPlugin plugin)
	{
		return InFlight.Contains(plugin);
	}

	public static async Task<bool> Install(ExternalPlugin plugin)
	{
		if (!InFlight.Add(plugin))
		{
			return false;
		}
		try
		{
			ExternalPluginInfo info = ExternalPlugins.Catalog[plugin];
			RunLog.Info("Installing " + info.DisplayName + " from " + info.RepoUrl, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\PluginInstaller.cs");
			bool flag = await DalamudReflector.AddPlugin(info.RepoUrl, info.InternalName);
			RunLog.Info(flag ? (info.DisplayName + " installed.") : (info.DisplayName + " install reported failure; the repo may need to be added manually."), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\PluginInstaller.cs");
			return flag;
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, $"Installing {plugin} threw", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\PluginInstaller.cs");
			return false;
		}
		finally
		{
			InFlight.Remove(plugin);
		}
	}
}
