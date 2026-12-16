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

	private const string TransientConfigurationFailed = "[ATM] BossMod Configuration.SetTransient failed";

	private const string HasModuleFailed = "[ATM] BossMod HasModuleByDataId failed";

	private const string MovementConfigType = "AIConfig";

	private const string MovementForbiddenField = "ForbidMovement";

	private const string AllowActionsField = "AllowActions";

	private const string ManualTargetField = "ManualTarget2";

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

	private readonly ICallGateSubscriber<List<string>, List<string>> setTransientConfiguration;

	private readonly ICallGateSubscriber<List<string>, object> setTransientConfigurationAction;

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

	private bool allowActionsConfigHeld;

	private bool manualTargetConfigHeld;

	private bool originalAllowActions;

	private bool originalManualTarget;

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
		setTransientConfiguration = pluginInterface.GetIpcSubscriber<List<string>, List<string>>("BossMod.Configuration.SetTransient");
		setTransientConfigurationAction = pluginInterface.GetIpcSubscriber<List<string>, object>("BossMod.Configuration.SetTransient");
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
		bool result = IpcGate.Invoke(setActive.HasFunction, () => setActive.InvokeFunc(presetName), fallback: false, "[ATM] BossMod SetActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		if (result && presetName == "Auto Treasure Maps")
		{
			HoldModernCombatConfiguration(presetName);
		}
		return result;
	}

	public bool ClearActive()
	{
		bool result = IpcGate.Invoke(clearActive.HasFunction, clearActiveCall, fallback: false, "[ATM] BossMod ClearActive failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		ReleaseModernCombatConfiguration();
		return result;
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

	public bool UsesModernMovementOnlyPreset()
	{
		string? preset = GetPreset("Auto Treasure Maps");
		return TreasureCombatPreset.HasModernMovementCore(preset) && !TreasureCombatPreset.HasLegacyRotationModules(preset);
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

	private void HoldModernCombatConfiguration(string presetName)
	{
		string? preset = GetPreset(presetName);
		if (!TreasureCombatPreset.HasModernMovementCore(preset) || TreasureCombatPreset.HasLegacyRotationModules(preset))
		{
			return;
		}
		RotationSolverIPC.Instance.HoldHenched();
		if (!setTransientConfiguration.HasFunction && !setTransientConfigurationAction.HasFunction)
		{
			return;
		}
		bool? allowActions = ReadConfigurationBool("AllowActions");
		bool? manualTarget = ReadConfigurationBool("ManualTarget2");
		if (allowActions.HasValue && !allowActionsConfigHeld)
		{
			originalAllowActions = allowActions.Value;
			if (!allowActions.Value && SetTransientConfigurationBool("AllowActions", value: true))
			{
				allowActionsConfigHeld = true;
			}
		}
		if (manualTarget.HasValue && !manualTargetConfigHeld)
		{
			originalManualTarget = manualTarget.Value;
			if (manualTarget.Value && SetTransientConfigurationBool("ManualTarget2", value: false))
			{
				manualTargetConfigHeld = true;
			}
		}
	}

	private void ReleaseModernCombatConfiguration()
	{
		RotationSolverIPC.Instance.ReleaseHenched();
		if (allowActionsConfigHeld)
		{
			allowActionsConfigHeld = false;
			RestoreConfigurationBool("AllowActions", transientValue: true, originalValue: originalAllowActions);
		}
		if (manualTargetConfigHeld)
		{
			manualTargetConfigHeld = false;
			RestoreConfigurationBool("ManualTarget2", transientValue: false, originalValue: originalManualTarget);
		}
	}

	private bool? ReadConfigurationBool(string field)
	{
		List<string> list = new List<string>(2);
		CollectionsMarshal.SetCount(list, 2);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		span[0] = "AIConfig";
		span[1] = field;
		List<string> result = IpcGate.Invoke(configuration.HasFunction, () => configuration.InvokeFunc(list, arg2: false), null, "[ATM] BossMod Configuration failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		bool value = default;
		if (result != null && result.Count == 1 && bool.TryParse(result[0], out value))
		{
			return value;
		}
		return null;
	}

	private bool SetTransientConfigurationBool(string field, bool value)
	{
		List<string> list = new List<string>(3);
		CollectionsMarshal.SetCount(list, 3);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		span[0] = "AIConfig";
		span[1] = field;
		span[2] = value ? "true" : "false";
		bool invoked = false;
		if (setTransientConfiguration.HasFunction)
		{
			IpcGate.Invoke(setTransientConfiguration.HasFunction, () => setTransientConfiguration.InvokeFunc(list), null, "[ATM] BossMod Configuration.SetTransient failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
			invoked = ReadConfigurationBool(field) == value;
		}
		if (!invoked && setTransientConfigurationAction.HasFunction)
		{
			IpcGate.Invoke(setTransientConfigurationAction.HasFunction, () => setTransientConfigurationAction.InvokeFunc(list), null, "[ATM] BossMod Configuration.SetTransient failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
			invoked = ReadConfigurationBool(field) == value;
		}
		return invoked;
	}

	private void RestoreConfigurationBool(string field, bool transientValue, bool originalValue)
	{
		bool? current = ReadConfigurationBool(field);
		bool value = ((current.HasValue && current.Value != transientValue) ? current.Value : originalValue);
		SetConfigurationBool(field, value);
	}

	private bool SetConfigurationBool(string field, bool value)
	{
		List<string> list = new List<string>(3);
		CollectionsMarshal.SetCount(list, 3);
		Span<string> span = CollectionsMarshal.AsSpan(list);
		span[0] = "AIConfig";
		span[1] = field;
		span[2] = value ? "true" : "false";
		IpcGate.Invoke(configuration.HasFunction, () => configuration.InvokeFunc(list, arg2: false), null, "[ATM] BossMod Configuration failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		return ReadConfigurationBool(field) == value;
	}

	private bool ReadMovementForbidden()
	{
		List<string> list = IpcGate.Invoke(configuration.HasFunction, () => configuration.InvokeFunc(movementForbiddenQuery, arg2: false), null, "[ATM] BossMod Configuration failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\BossModIPC.cs");
		bool result = default;
		return (list != null && list.Count == 1 && bool.TryParse(list[0], out result)) & result;
	}
}
