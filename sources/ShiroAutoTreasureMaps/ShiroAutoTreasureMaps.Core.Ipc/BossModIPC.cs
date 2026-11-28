using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class BossModIPC
{
	private const string SetActiveFailed = "[ATM] BossMod SetActive failed";

	private const string ClearActiveFailed = "[ATM] BossMod ClearActive failed";

	private const string GetActiveFailed = "[ATM] BossMod GetActive failed";

	private const string GetPresetFailed = "[ATM] BossMod GetPreset failed";

	private const string AddTransientFailed = "[ATM] BossMod AddTransientStrategy failed";

	private const string ClearTransientFailed = "[ATM] BossMod ClearTransientStrategy failed";

	private const string CreatePresetFailed = "[ATM] BossMod CreatePreset failed";

	private const string PauseMovementFailed = "[ATM] BossMod AI.PauseMovement failed";

	private const string IsNavigatingFailed = "[ATM] BossMod AI.IsNavigating failed";

	private const string IsMovingFailed = "[ATM] BossMod Movement.IsMoving failed";

	private const string ConfigurationFailed = "[ATM] BossMod Configuration failed";

	private const string HasModuleFailed = "[ATM] BossMod HasModuleByDataId failed";

	private const string MovementConfigType = "AIConfig";

	private const string MovementForbiddenField = "ForbidMovement";

	private static BossModIPC? instance;

	private readonly ICallGateSubscriber<string, bool> setActive;

	private readonly ICallGateSubscriber<bool> clearActive;

	private readonly ICallGateSubscriber<string> getActive;

	private readonly ICallGateSubscriber<string, string?> getPreset;

	private readonly ICallGateSubscriber<string, string, string, string, bool> addTransient;

	private readonly ICallGateSubscriber<string, string, string, bool> clearTransient;

	private readonly ICallGateSubscriber<string, bool, bool> createPreset;

	private readonly ICallGateSubscriber<bool, bool> pauseMovement;

	private readonly ICallGateSubscriber<bool> isNavigating;

	private readonly ICallGateSubscriber<bool> isMoving;

	private readonly ICallGateSubscriber<List<string>, bool, List<string>> configuration;

	private readonly ICallGateSubscriber<uint, bool> hasModuleByDataId;

	private readonly List<string> movementForbiddenQuery;

	private readonly Func<bool> clearActiveCall;

	private readonly Func<string?> getActiveCall;

	private readonly Func<bool> isNavigatingCall;

	private readonly Func<bool> isMovingCall;

	private readonly Action forbidMovementCall;

	private readonly Action allowMovementCall;

	private bool movementHeld;

	private bool movementForbiddenByUser;

	public static BossModIPC Instance => instance ?? (instance = new BossModIPC());

	public bool IsAvailable => setActive.HasFunction;

	public bool CanClearTransientStrategy => clearTransient.HasFunction;

	public bool MovementHeld => movementHeld;

	private BossModIPC()
	{
		int num = 2;
		List<string> list = new List<string>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		span[0] = "AIConfig";
		span[1] = "ForbidMovement";
		movementForbiddenQuery = list;
		IDalamudPluginInterface pluginInterface = Svc.PluginInterface;
		setActive = pluginInterface.GetIpcSubscriber<string, bool>("BossMod.Presets.SetActive");
		clearActive = pluginInterface.GetIpcSubscriber<bool>("BossMod.Presets.ClearActive");
		getActive = pluginInterface.GetIpcSubscriber<string>("BossMod.Presets.GetActive");
		getPreset = pluginInterface.GetIpcSubscriber<string, string>("BossMod.Presets.Get");
		addTransient = pluginInterface.GetIpcSubscriber<string, string, string, string, bool>("BossMod.Presets.AddTransientStrategy");
		clearTransient = pluginInterface.GetIpcSubscriber<string, string, string, bool>("BossMod.Presets.ClearTransientStrategy");
		createPreset = pluginInterface.GetIpcSubscriber<string, bool, bool>("BossMod.Presets.Create");
		pauseMovement = pluginInterface.GetIpcSubscriber<bool, bool>("BossMod.AI.PauseMovement");
		isNavigating = pluginInterface.GetIpcSubscriber<bool>("BossMod.AI.IsNavigating");
		isMoving = pluginInterface.GetIpcSubscriber<bool>("BossMod.Movement.IsMoving");
		configuration = pluginInterface.GetIpcSubscriber<List<string>, bool, List<string>>("BossMod.Configuration");
		hasModuleByDataId = pluginInterface.GetIpcSubscriber<uint, bool>("BossMod.HasModuleByDataId");
		clearActiveCall = clearActive.InvokeFunc;
		getActiveCall = getActive.InvokeFunc;
		isNavigatingCall = isNavigating.InvokeFunc;
		isMovingCall = isMoving.InvokeFunc;
		forbidMovementCall = () =>
		{
			pauseMovement.InvokeFunc(arg1: true);
		};
		allowMovementCall = () =>
		{
			pauseMovement.InvokeFunc(arg1: false);
		};
	}

	public bool SetActive(string presetName)
	{
		return IpcGate.Invoke(setActive.HasFunction, () => setActive.InvokeFunc(presetName), fallback: false, "[ATM] BossMod SetActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool ClearActive()
	{
		return IpcGate.Invoke(clearActive.HasFunction, clearActiveCall, fallback: false, "[ATM] BossMod ClearActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public string? GetActive()
	{
		return IpcGate.Invoke(getActive.HasFunction, getActiveCall, null, "[ATM] BossMod GetActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public string? GetPreset(string name)
	{
		return IpcGate.Invoke(getPreset.HasFunction, () => getPreset.InvokeFunc(name), null, "[ATM] BossMod GetPreset failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool AddTransientStrategy(string preset, string module, string track, string option)
	{
		return IpcGate.Invoke(addTransient.HasFunction, () => addTransient.InvokeFunc(preset, module, track, option), fallback: false, "[ATM] BossMod AddTransientStrategy failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool ClearTransientStrategy(string preset, string module, string track)
	{
		return IpcGate.Invoke(clearTransient.HasFunction, () => clearTransient.InvokeFunc(preset, module, track), fallback: false, "[ATM] BossMod ClearTransientStrategy failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool CreatePreset(string serialized, bool overwrite)
	{
		return IpcGate.Invoke(createPreset.HasFunction, () => createPreset.InvokeFunc(serialized, overwrite), fallback: false, "[ATM] BossMod CreatePreset failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool HoldMovement()
	{
		if (movementHeld || !pauseMovement.HasFunction)
		{
			return false;
		}
		movementForbiddenByUser = ReadMovementForbidden();
		IpcGate.Run(pauseMovement.HasFunction, forbidMovementCall, "[ATM] BossMod AI.PauseMovement failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		movementHeld = true;
		return true;
	}

	public bool ReleaseMovement()
	{
		if (!movementHeld)
		{
			return false;
		}
		movementHeld = false;
		IpcGate.Run(pauseMovement.HasFunction, movementForbiddenByUser ? forbidMovementCall : allowMovementCall, "[ATM] BossMod AI.PauseMovement failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		return true;
	}

	public bool IsNavigating()
	{
		return IpcGate.Invoke(isNavigating.HasFunction, isNavigatingCall, fallback: false, "[ATM] BossMod AI.IsNavigating failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool HasModuleFor(uint dataId)
	{
		return IpcGate.Invoke(hasModuleByDataId.HasFunction, () => hasModuleByDataId.InvokeFunc(dataId), fallback: false, "[ATM] BossMod HasModuleByDataId failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	public bool IsForcingMovement()
	{
		return IpcGate.Invoke(isMoving.HasFunction, isMovingCall, fallback: false, "[ATM] BossMod Movement.IsMoving failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
	}

	private bool ReadMovementForbidden()
	{
		List<string> list = IpcGate.Invoke(configuration.HasFunction, () => configuration.InvokeFunc(movementForbiddenQuery, arg2: false), null, "[ATM] BossMod Configuration failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		bool result = default;
		return (list != null && list.Count == 1 && bool.TryParse(list[0], out result)) & result;
	}
}
