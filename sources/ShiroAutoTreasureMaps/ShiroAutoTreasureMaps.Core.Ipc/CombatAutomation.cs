using System;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal static class CombatAutomation
{
	public const string MovementOnlyPreset = "Movement Only";

	private const int RetryMs = 2000;

	private static bool active;

	private static bool bossActivatedLogged;

	private static bool bossUnavailableLogged;

	private static bool bossRefusalLogged;

	private static bool bossEnableRequested;

	private static long nextBossAttemptAt;

	private static long nextHenchedRefreshAt;

	public static bool Active => active;

	public static void Enter(string scope)
	{
		if (!active)
		{
			active = true;
			bossActivatedLogged = false;
			bossRefusalLogged = false;
			bossEnableRequested = false;
			nextBossAttemptAt = 0L;
			nextHenchedRefreshAt = 0L;
			RunLog.Info(scope + ": combat automation is on; BossModReborn provides movement only and Rotation Solver Reborn follows the selected target.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\CombatAutomation.cs");
		}
		EnsureActive(scope);
	}

	public static void EnsureActive(string scope)
	{
		if (!active)
		{
			return;
		}
		long now = Environment.TickCount64;
		BossModIPC bossMod = BossModIPC.Instance;
		if (!bossMod.IsAvailable)
		{
			if (!bossUnavailableLogged)
			{
				bossUnavailableLogged = true;
				RunLog.Warning("BossMod IPC is not available; combat movement and boss-module avoidance will not run.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\CombatAutomation.cs");
			}
		}
		else if (!bossEnableRequested || bossMod.GetActive() != MovementOnlyPreset)
		{
			if (now >= nextBossAttemptAt)
			{
				nextBossAttemptAt = now + RetryMs;
				if (bossMod.SetActive(MovementOnlyPreset))
				{
					bossEnableRequested = true;
					if (!bossActivatedLogged)
					{
						bossActivatedLogged = true;
						RunLog.Info("BossModReborn is using its built-in 'Movement Only' preset; targeting is left to this plugin.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\CombatAutomation.cs");
					}
				}
				else if (!bossRefusalLogged)
				{
					bossRefusalLogged = true;
					RunLog.Warning("BossModReborn would not activate its built-in 'Movement Only' preset.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\CombatAutomation.cs");
				}
			}
		}
		if (!RotationSolverIPC.Instance.HenchedActive && now >= nextHenchedRefreshAt)
		{
			nextHenchedRefreshAt = now + RetryMs;
			RotationSolverIPC.Instance.StartHenched();
		}
	}

	public static void Exit(string scope)
	{
		bool wasActive = active;
		active = false;
		bossEnableRequested = false;
		nextBossAttemptAt = 0L;
		nextHenchedRefreshAt = 0L;
		BossModIPC.Instance.ClearActive();
		RotationSolverIPC.Instance.Stop();
		if (wasActive)
		{
			RunLog.Info(scope + ": combat automation is off.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\CombatAutomation.cs");
		}
	}
}
