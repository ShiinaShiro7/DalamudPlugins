using System;
using System.Globalization;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;
using clib.Services;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class AutoGoto(uint territoryId, Vector3 destination, float arriveWithin, bool landOnArrival) : AutoCommon
{
	private const float ArriveWithinMeters = 3f;

	internal const float DigSpotArriveWithinMeters = 2f;

	private const string StopArgument = "stop";

	private const string LandingScope = "goto-land";

	private const string Usage = "[ATM] Usage: /atm goto <territoryId> <x> <y> <z>, /atm goto spot, or /atm goto stop.";

	private static readonly char[] ArgumentSeparators = new char[2] { ' ', ',' };

	public static string? RefusalFor(bool runRunning)
	{
		if (clib.Services.Svc.Automation.CurrentTask is AutoGoto)
		{
			return Loc.T(L.Goto.Busy);
		}
		if (runRunning)
		{
			return Loc.T(L.Goto.StopRunFirst);
		}
		if (!ExternalPlugins.IsInstalled(ExternalPlugin.Vnavmesh))
		{
			return Loc.T(L.Goto.NeedsPlugins);
		}
		return null;
	}

	public static void HandleCommand(string arguments, bool runRunning)
	{
		Automation automation = clib.Services.Svc.Automation;
		uint value;
		Vector3 vector;
		if (arguments.Equals("stop", StringComparison.OrdinalIgnoreCase))
		{
			if (!(automation.CurrentTask is AutoGoto))
			{
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] No goto is running.");
				return;
			}
			automation.Stop();
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] Goto stopped.");
		}
		else if (!TryParse(arguments, out value, out vector))
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] Usage: /atm goto <territoryId> <x> <y> <z>, /atm goto spot, or /atm goto stop.");
		}
		else if (!Refused(runRunning))
		{
			ECommons.DalamudServices.Svc.Chat.Print($"{"[ATM]"} Goto: heading to {TerritoryNames.Of(value)} ({value}) at {vector.X:F1}, {vector.Y:F1}, {vector.Z:F1}.");
			automation.Start(new AutoGoto(value, vector, 3f, landOnArrival: false));
		}
	}

	public static void StartToSpot(in DigSpot spot, bool runRunning)
	{
		if (!Refused(runRunning))
		{
			string arg = MapCoordinates.Format(spot.MapCoordinates.X);
			string arg2 = MapCoordinates.Format(spot.MapCoordinates.Y);
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Goto.HeadingToSpot, spot.ZoneName, arg, arg2));
			clib.Services.Svc.Automation.Start(new AutoGoto(spot.TerritoryId, spot.Position, 2f, landOnArrival: true));
		}
	}

	protected override async Task Execute()
	{
		string zoneName = TerritoryNames.Of(territoryId);
		Diag($"Goto: travelling to {zoneName} ({territoryId}) at {destination} within {arriveWithin:F1}m, landing on it: {landOnArrival}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoGoto.cs");
		await HoldCombatMovementAndSettle("goto");
		try
		{
			bool arrived = await TravelTo(territoryId, destination, arriveWithin);
			bool flag = true;
			if (arrived && landOnArrival)
			{
				flag = await LandAndDismount(destination, 0f, "goto-land");
			}
			if (CancelToken.IsCancellationRequested)
			{
				Diag("Goto: cancelled.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoGoto.cs");
				return;
			}
			if (!arrived)
			{
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Goto.Failed, zoneName));
				return;
			}
			if (!flag)
			{
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Goto.LandFailed, zoneName));
				return;
			}
			Status = "Arrived";
			Diag($"Goto: arrived {Vector3.Distance(ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position ?? destination, destination):F1}m from the point.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoGoto.cs");
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Goto.Arrived, zoneName));
		}
		finally
		{
			ReleaseCombatMovement("goto");
		}
	}

	private static bool Refused(bool runRunning)
	{
		string text = RefusalFor(runRunning);
		if (text == null)
		{
			return false;
		}
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + text);
		return true;
	}

	private static bool TryParse(string arguments, out uint territoryId, out Vector3 destination)
	{
		territoryId = 0u;
		destination = default;
		string[] array = arguments.Split(ArgumentSeparators, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length != 4)
		{
			return false;
		}
		if (!uint.TryParse(array[0], NumberStyles.None, CultureInfo.InvariantCulture, out territoryId))
		{
			return false;
		}
		if (!TryParseCoordinate(array[1], out var value) || !TryParseCoordinate(array[2], out var value2) || !TryParseCoordinate(array[3], out var value3))
		{
			return false;
		}
		destination = new Vector3(value, value2, value3);
		return true;
	}

	private static bool TryParseCoordinate(string text, out float value)
	{
		if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
		{
			return float.IsFinite(value);
		}
		return false;
	}
}
