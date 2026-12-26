using System;
using System.IO;
using System.Text.Json;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.External;

internal static class NavexSettings
{
	private const string ConfigFileName = "Navex.json";

	private const string PayloadProperty = "Payload";

	private const string CancelOnInputProperty = "CancelMoveOnUserInput";

	private static bool warned;

	public static void WarnIfInputCancelsMovement()
	{
		if (!warned && InputCancelsMovement())
		{
			warned = true;
			RunLog.Warning("Navex cancels its path on movement input; warned the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\NavexSettings.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Run.ChatNavexInput));
		}
	}

	private static bool InputCancelsMovement()
	{
		string directoryName = Svc.PluginInterface.ConfigFile.DirectoryName;
		if (string.IsNullOrEmpty(directoryName))
		{
			return false;
		}
		string path = Path.Combine(directoryName, "Navex.json");
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			JsonElement root = jsonDocument.RootElement;
			JsonElement value2;
			if (root.TryGetProperty("CancelMoveOnUserInput", out value2))
			{
				return value2.ValueKind == JsonValueKind.True;
			}
			JsonElement value;
			return root.TryGetProperty("Payload", out value) && value.TryGetProperty("CancelMoveOnUserInput", out value2) && value2.ValueKind == JsonValueKind.True;
		}
		catch (Exception ex)
		{
			RunLog.Debug("Could not read Navex's settings: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\External\\NavexSettings.cs");
			return false;
		}
	}
}
