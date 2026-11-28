using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class NavmeshIPC
{
	public const int WaypointsUnavailable = -1;

	private const float AboveEveryTerrainY = 1024f;

	private const float BuildIdle = -1f;

	private const string IsReadyFailed = "[ATM] Navmesh IsReady failed";

	private const string BuildProgressFailed = "[ATM] Navmesh BuildProgress failed";

	private const string IsRunningFailed = "[ATM] Navmesh IsRunning failed";

	private const string SimpleMovePathfindFailed = "[ATM] Navmesh SimpleMove.PathfindInProgress failed";

	private const string NavPathfindFailed = "[ATM] Navmesh Nav.PathfindInProgress failed";

	private const string NearestPointFailed = "[ATM] Navmesh NearestPoint failed";

	private const string NearestPointReachableFailed = "[ATM] Navmesh NearestPointReachable failed";

	private const string PointOnFloorFailed = "[ATM] Navmesh PointOnFloor failed";

	private const string NumWaypointsFailed = "[ATM] Navmesh NumWaypoints failed";

	private const string ListWaypointsFailed = "[ATM] Navmesh ListWaypoints failed";

	private const string StopFailed = "[ATM] Navmesh Stop failed";

	private const string MoveToFailed = "[ATM] Navmesh Path.MoveTo failed";

	private const string GetToleranceFailed = "[ATM] Navmesh Path.GetTolerance failed";

	private const string PathfindAndMoveCloseToFailed = "[ATM] Navmesh SimpleMove.PathfindAndMoveCloseTo failed";

	private static NavmeshIPC? instance;

	private readonly ICallGateSubscriber<bool> pathIsRunning;

	private readonly ICallGateSubscriber<bool> simpleMovePathfindInProgress;

	private readonly ICallGateSubscriber<bool> navPathfindInProgress;

	private readonly ICallGateSubscriber<bool> navIsReady;

	private readonly ICallGateSubscriber<float> navBuildProgress;

	private readonly ICallGateSubscriber<Vector3, float, float, Vector3?> nearestPoint;

	private readonly ICallGateSubscriber<Vector3, float, float, Vector3?> nearestPointReachable;

	private readonly ICallGateSubscriber<Vector3, bool, float, Vector3?> pointOnFloor;

	private readonly ICallGateSubscriber<object> pathStop;

	private readonly ICallGateSubscriber<List<Vector3>, bool, object> pathMoveTo;

	private readonly ICallGateSubscriber<int> pathNumWaypoints;

	private readonly ICallGateSubscriber<List<Vector3>> pathListWaypoints;

	private readonly ICallGateSubscriber<float> pathGetTolerance;

	private readonly ICallGateSubscriber<Vector3, bool, float, bool> simpleMovePathfindAndMoveCloseTo;

	private readonly Func<bool> isRunningCall;

	private readonly Func<bool> simpleMovePathfindInProgressCall;

	private readonly Func<bool> navPathfindInProgressCall;

	private readonly Func<bool> isReadyCall;

	private readonly Func<float> buildProgressCall;

	private readonly Func<int> numWaypointsCall;

	private readonly Func<List<Vector3>?> listWaypointsCall;

	private readonly Func<float> getToleranceCall;

	private readonly Action stopCall;

	public static NavmeshIPC Instance => instance ?? (instance = new NavmeshIPC());

	private NavmeshIPC()
	{
		IDalamudPluginInterface pluginInterface = Svc.PluginInterface;
		pathIsRunning = pluginInterface.GetIpcSubscriber<bool>("vnavmesh.Path.IsRunning");
		simpleMovePathfindInProgress = pluginInterface.GetIpcSubscriber<bool>("vnavmesh.SimpleMove.PathfindInProgress");
		navPathfindInProgress = pluginInterface.GetIpcSubscriber<bool>("vnavmesh.Nav.PathfindInProgress");
		navIsReady = pluginInterface.GetIpcSubscriber<bool>("vnavmesh.Nav.IsReady");
		navBuildProgress = pluginInterface.GetIpcSubscriber<float>("vnavmesh.Nav.BuildProgress");
		nearestPoint = pluginInterface.GetIpcSubscriber<Vector3, float, float, Vector3?>("vnavmesh.Query.Mesh.NearestPoint");
		nearestPointReachable = pluginInterface.GetIpcSubscriber<Vector3, float, float, Vector3?>("vnavmesh.Query.Mesh.NearestPointReachable");
		pointOnFloor = pluginInterface.GetIpcSubscriber<Vector3, bool, float, Vector3?>("vnavmesh.Query.Mesh.PointOnFloor");
		pathStop = pluginInterface.GetIpcSubscriber<object>("vnavmesh.Path.Stop");
		pathMoveTo = pluginInterface.GetIpcSubscriber<List<Vector3>, bool, object>("vnavmesh.Path.MoveTo");
		pathNumWaypoints = pluginInterface.GetIpcSubscriber<int>("vnavmesh.Path.NumWaypoints");
		pathListWaypoints = pluginInterface.GetIpcSubscriber<List<Vector3>>("vnavmesh.Path.ListWaypoints");
		pathGetTolerance = pluginInterface.GetIpcSubscriber<float>("vnavmesh.Path.GetTolerance");
		simpleMovePathfindAndMoveCloseTo = pluginInterface.GetIpcSubscriber<Vector3, bool, float, bool>("vnavmesh.SimpleMove.PathfindAndMoveCloseTo");
		isRunningCall = pathIsRunning.InvokeFunc;
		simpleMovePathfindInProgressCall = simpleMovePathfindInProgress.InvokeFunc;
		navPathfindInProgressCall = navPathfindInProgress.InvokeFunc;
		isReadyCall = navIsReady.InvokeFunc;
		buildProgressCall = navBuildProgress.InvokeFunc;
		numWaypointsCall = pathNumWaypoints.InvokeFunc;
		listWaypointsCall = pathListWaypoints.InvokeFunc;
		getToleranceCall = pathGetTolerance.InvokeFunc;
		stopCall = pathStop.InvokeAction;
	}

	public bool IsReady()
	{
		return IpcGate.Invoke(navIsReady.HasFunction, isReadyCall, fallback: true, "[ATM] Navmesh IsReady failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public float BuildProgress()
	{
		return IpcGate.Invoke(navBuildProgress.HasFunction, buildProgressCall, -1f, "[ATM] Navmesh BuildProgress failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public bool IsRunning()
	{
		return IpcGate.Invoke(pathIsRunning.HasFunction, isRunningCall, fallback: false, "[ATM] Navmesh IsRunning failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public bool IsPathfinding()
	{
		if (!IpcGate.Invoke(simpleMovePathfindInProgress.HasFunction, simpleMovePathfindInProgressCall, fallback: false, "[ATM] Navmesh SimpleMove.PathfindInProgress failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs"))
		{
			return IpcGate.Invoke(navPathfindInProgress.HasFunction, navPathfindInProgressCall, fallback: false, "[ATM] Navmesh Nav.PathfindInProgress failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
		}
		return true;
	}

	public bool IsBusy()
	{
		if (!IsRunning())
		{
			return IsPathfinding();
		}
		return true;
	}

	public float Tolerance()
	{
		return IpcGate.Invoke(pathGetTolerance.HasFunction, getToleranceCall, 0f, "[ATM] Navmesh Path.GetTolerance failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public Vector3? NearestPoint(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		return IpcGate.Invoke(nearestPoint.HasFunction, () => nearestPoint.InvokeFunc(position, halfExtentXZ, halfExtentY), null, "[ATM] Navmesh NearestPoint failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public Vector3? NearestPointReachable(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		return IpcGate.Invoke(nearestPointReachable.HasFunction, () => nearestPointReachable.InvokeFunc(position, halfExtentXZ, halfExtentY), null, "[ATM] Navmesh NearestPointReachable failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public Vector3? NearestStandablePoint(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		return NearestPointReachable(position, halfExtentXZ, halfExtentY) ?? NearestPoint(position, halfExtentXZ, halfExtentY);
	}

	public Vector3? PointOnFloor(Vector3 point, bool allowUnlandable, float halfExtentXZ)
	{
		return IpcGate.Invoke(pointOnFloor.HasFunction, () => pointOnFloor.InvokeFunc(point, allowUnlandable, halfExtentXZ), null, "[ATM] Navmesh PointOnFloor failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public Vector3? HighestFloor(Vector3 point, bool allowUnlandable, float halfExtentXZ)
	{
		Vector3 point2 = point;
		point2.Y = 1024f;
		return PointOnFloor(point2, allowUnlandable, halfExtentXZ);
	}

	public int NumWaypoints()
	{
		return IpcGate.Invoke(pathNumWaypoints.HasFunction, numWaypointsCall, -1, "[ATM] Navmesh NumWaypoints failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public Vector3? CurrentWaypoint()
	{
		List<Vector3> list = IpcGate.Invoke(pathListWaypoints.HasFunction, listWaypointsCall, null, "[ATM] Navmesh ListWaypoints failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
		if (list == null || list.Count <= 0)
		{
			return null;
		}
		return list[0];
	}

	public void Stop()
	{
		IpcGate.Run(pathStop.HasAction, stopCall, "[ATM] Navmesh Stop failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public bool PathfindAndMoveCloseTo(Vector3 destination, bool fly, float arriveWithin)
	{
		return IpcGate.Invoke(simpleMovePathfindAndMoveCloseTo.HasFunction, () => simpleMovePathfindAndMoveCloseTo.InvokeFunc(destination, fly, arriveWithin), fallback: false, "[ATM] Navmesh SimpleMove.PathfindAndMoveCloseTo failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}

	public void MoveAlong(List<Vector3> waypoints, bool fly)
	{
		IpcGate.Run(pathMoveTo.HasAction, () =>
		{
			pathMoveTo.InvokeAction(waypoints, fly);
		}, "[ATM] Navmesh Path.MoveTo failed", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavmeshIPC.cs");
	}
}
