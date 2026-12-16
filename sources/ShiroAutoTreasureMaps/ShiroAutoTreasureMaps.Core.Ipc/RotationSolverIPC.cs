using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class RotationSolverIPC
{
	private enum StateCommandType : byte
	{
		Off = 0,
		Henched = 5
	}

	private enum TargetHostileType : byte
	{
		AllTargetsCanAttack = 0
	}

	private enum SettingOverride : byte
	{
		UseSetting = 0,
		ForceOff = 1
	}

	private static RotationSolverIPC? instance;

	private readonly ICallGateSubscriber<StateCommandType, object> changeOperatingMode;

	private readonly ICallGateSubscriber<StateCommandType, TargetHostileType, SettingOverride, SettingOverride, SettingOverride, object> changeOperatingModeWithOverrides;

	private readonly ICallGateSubscriber<bool> autorotationActive;

	private bool henchedActive;

	private bool unavailableLogged;

	public bool HenchedActive => henchedActive;

	public static RotationSolverIPC Instance => instance ?? (instance = new RotationSolverIPC());

	public bool IsAvailable
	{
		get
		{
			if (changeOperatingMode.HasAction)
			{
				return autorotationActive.HasFunction;
			}
			return false;
		}
	}

	private RotationSolverIPC()
	{
		IDalamudPluginInterface pluginInterface = Svc.PluginInterface;
		changeOperatingMode = pluginInterface.GetIpcSubscriber<StateCommandType, object>("RotationSolverReborn.ChangeOperatingMode");
		changeOperatingModeWithOverrides = pluginInterface.GetIpcSubscriber<StateCommandType, TargetHostileType, SettingOverride, SettingOverride, SettingOverride, object>("RotationSolverReborn.ChangeOperatingModeWithOverrides");
		autorotationActive = pluginInterface.GetIpcSubscriber<bool>("RotationSolverReborn.AutorotationActive");
	}

	public bool IsAutorotationActive()
	{
		return IpcGate.Invoke(autorotationActive.HasFunction, autorotationActive.InvokeFunc, fallback: false, "[ATM] RotationSolver AutorotationActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
	}

	public bool StartHenched()
	{
		if (!IsAvailable)
		{
			if (!unavailableLogged)
			{
				unavailableLogged = true;
				RunLog.Warning("Rotation Solver Reborn IPC is not available; no damage rotation will run.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
			}
			return false;
		}
		bool result;
		if (changeOperatingModeWithOverrides.HasAction)
		{
			result = IpcGate.Invoke(changeOperatingModeWithOverrides.HasAction, () =>
			{
				changeOperatingModeWithOverrides.InvokeAction(StateCommandType.Henched, TargetHostileType.AllTargetsCanAttack, SettingOverride.ForceOff, SettingOverride.UseSetting, SettingOverride.UseSetting);
				return true;
			}, fallback: false, "[ATM] RotationSolver ChangeOperatingModeWithOverrides failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
		else
		{
			result = IpcGate.Invoke(changeOperatingMode.HasAction, () =>
			{
				changeOperatingMode.InvokeAction(StateCommandType.Henched);
				return true;
			}, fallback: false, "[ATM] RotationSolver ChangeOperatingMode failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
		if (result && !henchedActive)
		{
			RunLog.Info("Rotation Solver Reborn is in Henched mode; it follows the target chosen by this plugin.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
		henchedActive |= result;
		return result;
	}

	public void Stop()
	{
		if (!changeOperatingMode.HasAction)
		{
			return;
		}
		bool result = IpcGate.Invoke(changeOperatingMode.HasAction, () =>
		{
			changeOperatingMode.InvokeAction(StateCommandType.Off);
			return true;
		}, fallback: false, "[ATM] RotationSolver ChangeOperatingMode failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		if (result && henchedActive)
		{
			RunLog.Info("Rotation Solver Reborn is off.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
		henchedActive = false;
	}
}
