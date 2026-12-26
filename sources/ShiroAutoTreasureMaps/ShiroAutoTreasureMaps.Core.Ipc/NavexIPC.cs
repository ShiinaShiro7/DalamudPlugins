using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;
using ShiroAutoTreasureMaps.Core.Game.Ops;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class NavexIPC
{
	private const int ModeHybrid = 0;

	private const int ModeGround = 1;

	private const int PlanInvalid = 0;

	private const int PlanPlanning = 1;

	private const int PlanReady = 2;

	private const int PlanMoving = 3;

	private const int PlanPaused = 4;

	private const string IsReadyFailed = "[ATM] Navex IsReady failed";

	private const string BuildProgressFailed = "[ATM] Navex build progress failed";

	private const string CurrentPlanFailed = "[ATM] Navex current plan failed";

	private const string PlanInfoFailed = "[ATM] Navex plan info failed";

	private const string NearestPointFailed = "[ATM] Navex nearest point failed";

	private const string PointOnFloorFailed = "[ATM] Navex floor query failed";

	private const string StopFailed = "[ATM] Navex Move.Stop failed";

	private const string MoveToFailed = "[ATM] Navex Move.To failed";

	private static NavexIPC? instance;

	private readonly ICallGateSubscriber<bool> navIsReady;

	private readonly ICallGateSubscriber<float> navGroundProgress;

	private readonly ICallGateSubscriber<float> navFlightProgress;

	private readonly ICallGateSubscriber<Vector3, Vector3, Vector3?> groundNearestPoint;

	private readonly ICallGateSubscriber<Vector3, float, bool> groundContains;

	private readonly ICallGateSubscriber<Vector2, Vector3?> resolveWorldXZ;

	private readonly ICallGateSubscriber<Vector3, int, float, ulong> moveTo;

	private readonly ICallGateSubscriber<ulong> moveCurrentPlanId;

	private readonly ICallGateSubscriber<object> moveStop;

	private readonly ICallGateSubscriber<ulong, (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)> planGetInfo;

	private float lastMoveTolerance;

	public static NavexIPC Instance => instance ?? (instance = new NavexIPC());

	private NavexIPC()
	{
		IDalamudPluginInterface pluginInterface = Svc.PluginInterface;
		navIsReady = pluginInterface.GetIpcSubscriber<bool>("Navex.Nav.IsReady");
		navGroundProgress = pluginInterface.GetIpcSubscriber<float>("Navex.Nav.GroundProgress");
		navFlightProgress = pluginInterface.GetIpcSubscriber<float>("Navex.Nav.FlightProgress");
		groundNearestPoint = pluginInterface.GetIpcSubscriber<Vector3, Vector3, Vector3?>("Navex.Query.Ground.NearestPoint");
		groundContains = pluginInterface.GetIpcSubscriber<Vector3, float, bool>("Navex.Query.Ground.Contains");
		resolveWorldXZ = pluginInterface.GetIpcSubscriber<Vector2, Vector3?>("Navex.Query.ResolveWorldXZ");
		moveTo = pluginInterface.GetIpcSubscriber<Vector3, int, float, ulong>("Navex.Move.To");
		moveCurrentPlanId = pluginInterface.GetIpcSubscriber<ulong>("Navex.Move.CurrentPlanID");
		moveStop = pluginInterface.GetIpcSubscriber<object>("Navex.Move.Stop");
		planGetInfo = pluginInterface.GetIpcSubscriber<ulong, (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)>("Navex.Plan.GetInfo");
	}

	public bool IsReady()
	{
		return IpcGate.Invoke(navIsReady.HasFunction, navIsReady.InvokeFunc, fallback: false, IsReadyFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
	}

	public float BuildProgress()
	{
		float ground = IpcGate.Invoke(navGroundProgress.HasFunction, navGroundProgress.InvokeFunc, -1f, BuildProgressFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
		float flight = IpcGate.Invoke(navFlightProgress.HasFunction, navFlightProgress.InvokeFunc, -1f, BuildProgressFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
		return Math.Max(ground, flight);
	}

	private ulong CurrentPlanId()
	{
		return IpcGate.Invoke(moveCurrentPlanId.HasFunction, moveCurrentPlanId.InvokeFunc, 0uL, CurrentPlanFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
	}

	private (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)? CurrentPlanInfo()
	{
		ulong planId = CurrentPlanId();
		if (planId == 0 || !planGetInfo.HasFunction)
		{
			return null;
		}
		try
		{
			var info = planGetInfo.InvokeFunc(planId);
			if (info.State == PlanInvalid)
			{
				return null;
			}
			return info;
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, PlanInfoFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
			return null;
		}
	}

	public bool IsRunning()
	{
		var info = CurrentPlanInfo();
		if (!info.HasValue)
		{
			return false;
		}
		int state = info.Value.State;
		if (state != PlanReady && state != PlanMoving)
		{
			return state == PlanPaused;
		}
		return true;
	}

	public bool IsPathfinding()
	{
		var info = CurrentPlanInfo();
		return info.HasValue && info.Value.State == PlanPlanning;
	}

	public bool IsBusy()
	{
		if (CurrentPlanId() == 0)
		{
			return false;
		}
		var info = CurrentPlanInfo();
		if (!info.HasValue)
		{
			return true;
		}
		int state = info.Value.State;
		if (state != PlanPlanning && state != PlanReady && state != PlanMoving)
		{
			return state == PlanPaused;
		}
		return true;
	}

	public float Tolerance()
	{
		if (!IsBusy())
		{
			return 0f;
		}
		return lastMoveTolerance;
	}

	public Vector3? NearestPoint(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		Vector3 halfExtents = new Vector3(halfExtentXZ, halfExtentY, halfExtentXZ);
		return IpcGate.Invoke(groundNearestPoint.HasFunction, () => groundNearestPoint.InvokeFunc(position, halfExtents), null, NearestPointFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
	}

	public Vector3? NearestPointReachable(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		return NearestPoint(position, halfExtentXZ, halfExtentY);
	}

	public Vector3? NearestStandablePoint(Vector3 position, float halfExtentXZ = 5f, float halfExtentY = 5f)
	{
		return NearestPointReachable(position, halfExtentXZ, halfExtentY) ?? NearestPoint(position, halfExtentXZ, halfExtentY);
	}

	public Vector3? PointOnFloor(Vector3 point, bool allowUnlandable, float halfExtentXZ)
	{
		Vector3? resolved = IpcGate.Invoke(resolveWorldXZ.HasFunction, () => resolveWorldXZ.InvokeFunc(new Vector2(point.X, point.Z)), null, PointOnFloorFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
		if (resolved.HasValue && IsGroundPoint(resolved.Value))
		{
			return resolved;
		}
		return NearestPoint(point, halfExtentXZ, 2048f);
	}

	private bool IsGroundPoint(Vector3 point)
	{
		return IpcGate.Invoke(groundContains.HasFunction, () => groundContains.InvokeFunc(point, 5f), fallback: false, PointOnFloorFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
	}

	public Vector3? HighestFloor(Vector3 point, bool allowUnlandable, float halfExtentXZ)
	{
		Vector3 point2 = point;
		point2.Y = 1024f;
		return PointOnFloor(point2, allowUnlandable, halfExtentXZ);
	}

	public int NumWaypoints()
	{
		var info = CurrentPlanInfo();
		if (!info.HasValue || info.Value.Waypoints == null)
		{
			return -1;
		}
		return info.Value.Waypoints.Count;
	}

	public Vector3? CurrentWaypoint()
	{
		var info = CurrentPlanInfo();
		if (!info.HasValue || info.Value.Waypoints == null || info.Value.Waypoints.Count <= 0)
		{
			return null;
		}
		return info.Value.Waypoints[0];
	}

	public void Stop()
	{
		lastMoveTolerance = 0f;
		DirectMovement.Stop();
		IpcGate.Run(moveStop.HasAction, moveStop.InvokeAction, StopFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
	}

	public bool PathfindAndMoveCloseTo(Vector3 destination, bool fly, float arriveWithin)
	{
		int mode = (fly ? ModeHybrid : ModeGround);
		bool started = IpcGate.Invoke(moveTo.HasFunction, () => moveTo.InvokeFunc(destination, mode, arriveWithin) != 0, fallback: false, MoveToFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
		if (started)
		{
			lastMoveTolerance = arriveWithin;
		}
		return started;
	}

	public bool PathfindAndMoveHybrid(Vector3 destination, float arriveWithin)
	{
		bool started = IpcGate.Invoke(moveTo.HasFunction, () => moveTo.InvokeFunc(destination, ModeHybrid, arriveWithin) != 0, fallback: false, MoveToFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
		if (started)
		{
			lastMoveTolerance = arriveWithin;
		}
		return started;
	}

	public void MoveAlong(List<Vector3> waypoints, bool fly)
	{
		if (waypoints == null || waypoints.Count == 0)
		{
			return;
		}
		if (!fly)
		{
			IpcGate.Run(moveStop.HasAction, moveStop.InvokeAction, StopFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexIPC.cs");
			if (DirectMovement.MoveAlong(waypoints))
			{
				return;
			}
		}
		PathfindAndMoveCloseTo(waypoints[waypoints.Count - 1], fly, 0.5f);
	}
}
