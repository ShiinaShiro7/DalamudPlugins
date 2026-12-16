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
		Auto = 1,
		TargetOnly = 2,
		Manual = 3,
		AutoDuty = 4,
		Henched = 5,
		PvP = 6
	}

	private const string ChangeOperatingModeFailed = "[ATM] RotationSolver ChangeOperatingMode failed";

	private const string AutorotationActiveFailed = "[ATM] RotationSolver AutorotationActive failed";

	private static RotationSolverIPC? instance;

	private readonly ICallGateSubscriber<StateCommandType, object> changeOperatingMode;

	private readonly ICallGateSubscriber<bool> autorotationActive;

	private bool henchedByUs;

	private bool unavailableLogged;

	private bool externallyActiveLogged;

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
		autorotationActive = pluginInterface.GetIpcSubscriber<bool>("RotationSolverReborn.AutorotationActive");
	}

	public bool IsAutorotationActive()
	{
		return IpcGate.Invoke(autorotationActive.HasFunction, autorotationActive.InvokeFunc, fallback: true, "[ATM] RotationSolver AutorotationActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
	}

	public bool HoldHenched()
	{
		if (henchedByUs)
		{
			return true;
		}
		if (!IsAvailable)
		{
			if (!unavailableLogged)
			{
				unavailableLogged = true;
				RunLog.Warning("Rotation Solver Reborn IPC is not available; the modern BossMod combat preset cannot start a damage rotation.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
			}
			return false;
		}
		if (IsAutorotationActive())
		{
			if (!externallyActiveLogged)
			{
				externallyActiveLogged = true;
				RunLog.Info("Rotation Solver Reborn is already active; leaving its current targeting mode unchanged.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
			}
			return false;
		}
		bool result = IpcGate.Invoke(changeOperatingMode.HasAction, () =>
		{
			changeOperatingMode.InvokeAction(StateCommandType.Henched);
			return true;
		}, fallback: false, "[ATM] RotationSolver ChangeOperatingMode failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		henchedByUs = result;
		if (result)
		{
			RunLog.Info("Rotation Solver Reborn is in Henched mode while the treasure combat preset is active.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
		return result;
	}

	public void ReleaseHenched()
	{
		if (!henchedByUs)
		{
			return;
		}
		bool result = IpcGate.Invoke(changeOperatingMode.HasAction, () =>
		{
			changeOperatingMode.InvokeAction(StateCommandType.Off);
			return true;
		}, fallback: false, "[ATM] RotationSolver ChangeOperatingMode failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		if (result)
		{
			henchedByUs = false;
			RunLog.Info("Rotation Solver Reborn leaves Henched mode because the treasure combat preset is no longer active.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\RotationSolverIPC.cs");
		}
	}
}
