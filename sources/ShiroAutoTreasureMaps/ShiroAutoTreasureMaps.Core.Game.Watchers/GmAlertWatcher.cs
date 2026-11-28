using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using ECommons.Automation;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Game.Watchers;

internal sealed class GmAlertWatcher : IDisposable
{
	private const uint GmStatusMin = 1u;

	private const uint GmStatusMax = 3u;

	private const int ScanIntervalMs = 250;

	private const int BeepCountMax = 100;

	private const int BeepFrequencyMinHz = 37;

	private const int BeepFrequencyMaxHz = 32767;

	private const int BeepDurationMaxMs = 5000;

	private const string KillGameCommand = "/xlkill";

	private bool fired;

	private long nextScanAtMs;

	public GmAlertWatcher()
	{
		Svc.Framework.Update += OnUpdate;
	}

	public void Dispose()
	{
		Svc.Framework.Update -= OnUpdate;
	}

	public static void PlayBeeps(int count, int frequencyHz, int durationMs)
	{
		int beeps = Math.Clamp(count, 1, 100);
		int frequency = Math.Clamp(frequencyHz, 37, 32767);
		int duration = Math.Clamp(durationMs, 1, 5000);
		Task.Run(() =>
		{
			for (int i = 0; i < beeps; i++)
			{
				try
				{
					Console.Beep(frequency, duration);
				}
				catch (Exception ex)
				{
					RunLog.Debug("Console.Beep failed: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\GmAlertWatcher.cs");
					break;
				}
			}
		});
	}

	private void OnUpdate(IFramework _)
	{
		long tickCount = Environment.TickCount64;
		if (tickCount < nextScanAtMs)
		{
			return;
		}
		nextScanAtMs = tickCount + 250;
		Configuration configuration = Plugin.Instance.Configuration;
		if (AnyActionEnabled(configuration))
		{
			IPlayerCharacter playerCharacter = FindNearbyGm();
			if (playerCharacter != null)
			{
				if (!fired)
				{
					fired = true;
					FireAlerts(configuration, playerCharacter);
				}
				return;
			}
		}
		fired = false;
	}

	private static IPlayerCharacter? FindNearbyGm()
	{
		IObjectTable objects = Svc.Objects;
		IPlayerCharacter localPlayer = objects.LocalPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		for (int i = 0; i < objects.Length; i++)
		{
			if (objects[i] is IPlayerCharacter playerCharacter && playerCharacter.EntityId != localPlayer.EntityId)
			{
				uint rowId = playerCharacter.OnlineStatus.RowId;
				if (rowId >= 1 && rowId <= 3)
				{
					return playerCharacter;
				}
			}
		}
		return null;
	}

	private static bool AnyActionEnabled(Configuration configuration)
	{
		if (!configuration.GmAlertStopRun && !configuration.GmAlertToast && !configuration.GmAlertChat && !configuration.GmAlertSound && !configuration.GmAlertKillGame)
		{
			return configuration.GmAlertCommands.Count > 0;
		}
		return true;
	}

	private static void FireAlerts(Configuration configuration, IPlayerCharacter gm)
	{
		string name = gm.Name.TextValue;
		RunLog.Warning($"GM detected nearby: {name} (OnlineStatus {gm.OnlineStatus.RowId}). Firing the GM alert.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\GmAlertWatcher.cs");
		if (configuration.GmAlertStopRun)
		{
			RunGuarded(() =>
			{
				Plugin.Instance.Controller.Stop();
			}, "stopping the run");
		}
		if (configuration.GmAlertToast)
		{
			RunGuarded(() =>
			{
				Svc.Toasts.ShowNormal("GM " + name + " is nearby!");
			}, "toast");
		}
		if (configuration.GmAlertChat)
		{
			RunGuarded(() =>
			{
				Svc.Chat.PrintError("[ATM] GM " + name + " is nearby!");
			}, "chat print");
		}
		if (configuration.GmAlertSound)
		{
			PlayBeeps(configuration.GmAlertBeepCount, configuration.GmAlertBeepFrequencyHz, configuration.GmAlertBeepDurationMs);
		}
		List<string> gmAlertCommands = configuration.GmAlertCommands;
		for (int num = 0; num < gmAlertCommands.Count; num++)
		{
			string command = gmAlertCommands[num];
			RunGuarded(() =>
			{
				Chat.ExecuteCommand(command);
			}, "command '" + command + "'");
		}
		if (configuration.GmAlertKillGame)
		{
			RunGuarded(() =>
			{
				Chat.ExecuteCommand("/xlkill");
			}, "/xlkill");
		}
	}

	private static void RunGuarded(Action reaction, string what)
	{
		try
		{
			reaction();
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "GM alert: " + what + " threw.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\GmAlertWatcher.cs");
		}
	}
}
