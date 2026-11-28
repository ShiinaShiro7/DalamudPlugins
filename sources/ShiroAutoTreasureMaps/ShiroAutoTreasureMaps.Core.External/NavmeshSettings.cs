using System;
using System.IO;
using System.Text.Json;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.External;

internal static class NavmeshSettings
{
	private const string ConfigFileName = "vnavmesh.json";

	private const string PayloadProperty = "Payload";

	private const string CancelOnInputProperty = "CancelMoveOnUserInput";

	private static bool warned;

	public static void WarnIfInputCancelsMovement()
	{
		if (!warned && InputCancelsMovement())
		{
			warned = true;
			RunLog.Warning("The pathfinder cancels its path on movement input; warned the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\NavmeshSettings.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatNavmeshInput));
		}
	}

	private static bool InputCancelsMovement()
	{
		string directoryName = Svc.PluginInterface.ConfigFile.DirectoryName;
		if (string.IsNullOrEmpty(directoryName))
		{
			return false;
		}
		string path = Path.Combine(directoryName, "vnavmesh.json");
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			JsonElement value;
			JsonElement value2;
			return jsonDocument.RootElement.TryGetProperty("Payload", out value) && value.TryGetProperty("CancelMoveOnUserInput", out value2) && value2.ValueKind == JsonValueKind.True;
		}
		catch (Exception ex)
		{
			RunLog.Debug("Could not read the pathfinder's settings: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\NavmeshSettings.cs");
			return false;
		}
	}
}
