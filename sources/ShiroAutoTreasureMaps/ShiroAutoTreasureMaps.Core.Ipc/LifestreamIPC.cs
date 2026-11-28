using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class LifestreamIPC
{
	private const string TravelFailed = "[ATM] Lifestream TPAndChangeWorld failed";

	private const string IsBusyFailed = "[ATM] Lifestream IsBusy failed";

	private const string CanVisitFailed = "[ATM] Lifestream CanVisitSameDC failed";

	private const string AbortFailed = "[ATM] Lifestream Abort failed";

	private static LifestreamIPC? instance;

	private readonly ICallGateSubscriber<string, bool, string?, bool, int?, bool?, bool?, object> travel;

	private readonly ICallGateSubscriber<bool> isBusy;

	private readonly ICallGateSubscriber<string, bool> canVisitSameDc;

	private readonly ICallGateSubscriber<object> abort;

	public static LifestreamIPC Instance => instance ?? (instance = new LifestreamIPC());

	public bool IsAvailable
	{
		get
		{
			if (travel.HasAction)
			{
				return isBusy.HasFunction;
			}
			return false;
		}
	}

	private LifestreamIPC()
	{
		IDalamudPluginInterface pluginInterface = Svc.PluginInterface;
		travel = pluginInterface.GetIpcSubscriber<string, bool, string, bool, int?, bool?, bool?, object>("Lifestream.TPAndChangeWorld");
		isBusy = pluginInterface.GetIpcSubscriber<bool>("Lifestream.IsBusy");
		canVisitSameDc = pluginInterface.GetIpcSubscriber<string, bool>("Lifestream.CanVisitSameDC");
		abort = pluginInterface.GetIpcSubscriber<object>("Lifestream.Abort");
	}

	public bool IsBusy()
	{
		return IpcGate.Invoke(isBusy.HasFunction, isBusy.InvokeFunc, fallback: false, "[ATM] Lifestream IsBusy failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\LifestreamIPC.cs");
	}

	public bool CanVisit(string worldName)
	{
		if (canVisitSameDc.HasFunction)
		{
			return IpcGate.Invoke(hasFunction: true, () => canVisitSameDc.InvokeFunc(worldName), fallback: false, "[ATM] Lifestream CanVisitSameDC failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\LifestreamIPC.cs");
		}
		return true;
	}

	public static bool IsGateway(uint aetheryteId)
	{
		if (aetheryteId == 2 || aetheryteId - 8 <= 1)
		{
			return true;
		}
		return false;
	}

	public void ChangeWorld(string worldName, uint gatewayAetheryteId)
	{
		int? gateway = (IsGateway(gatewayAetheryteId) ? new int?((int)gatewayAetheryteId) : ((int?)null));
		IpcGate.Run(travel.HasAction, () =>
		{
			travel.InvokeAction(worldName, arg2: false, null, arg4: true, gateway, false, false);
		}, "[ATM] Lifestream TPAndChangeWorld failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\LifestreamIPC.cs");
	}

	public void Abort()
	{
		IpcGate.Run(abort.HasAction, abort.InvokeAction, "[ATM] Lifestream Abort failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\LifestreamIPC.cs");
	}
}
