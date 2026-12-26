using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Ipc;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Ipc;

internal sealed class NavexPathfindIPC
{
	private const string PathfindFailed = "[ATM] Navex path query failed";

	private const int ModeHybrid = 0;

	private const int ModeGround = 1;

	private const int PlanInvalid = 0;

	private const int PlanPlanning = 1;

	private const int PlanReady = 2;

	private const int PlanMoving = 3;

	private const int PlanPaused = 4;

	private const int PlanFailed = 8;

	private static NavexPathfindIPC? instance;

	private readonly ICallGateSubscriber<Vector3, Vector3, int, float, ulong> planCreate;

	private readonly ICallGateSubscriber<ulong, (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)> planGetInfo;

	private readonly ICallGateSubscriber<ulong, object> planRelease;

	public static NavexPathfindIPC Instance => instance ?? (instance = new NavexPathfindIPC());

	private NavexPathfindIPC()
	{
		planCreate = Svc.PluginInterface.GetIpcSubscriber<Vector3, Vector3, int, float, ulong>("Navex.Plan.Create");
		planGetInfo = Svc.PluginInterface.GetIpcSubscriber<ulong, (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)>("Navex.Plan.GetInfo");
		planRelease = Svc.PluginInterface.GetIpcSubscriber<ulong, object>("Navex.Plan.Release");
	}

	public Task<List<Vector3>>? Pathfind(Vector3 from, Vector3 to, bool fly)
	{
		if (!planCreate.HasFunction || !planGetInfo.HasFunction)
		{
			return null;
		}
		return PathfindAsync(from, to, fly);
	}

	private async Task<List<Vector3>> PathfindAsync(Vector3 from, Vector3 to, bool fly)
	{
		ulong planId = 0uL;
		try
		{
			planId = planCreate.InvokeFunc(from, to, fly ? ModeHybrid : ModeGround, 0f);
			if (planId == 0)
			{
				return new List<Vector3>();
			}
			while (true)
			{
				var info = planGetInfo.InvokeFunc(planId);
				if (info.State == PlanPlanning)
				{
					await Task.Delay(50).ConfigureAwait(false);
					continue;
				}
				if (info.State == PlanReady || info.State == PlanMoving || info.State == PlanPaused || info.State == PlanFailed)
				{
					return WaypointsWithStart(from, info.Waypoints, info.State != PlanFailed);
				}
				if (info.State == PlanInvalid)
				{
					return new List<Vector3>();
				}
				return new List<Vector3>();
			}
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, PathfindFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexPathfindIPC.cs");
			return new List<Vector3>();
		}
		finally
		{
			if (planId != 0 && planRelease.HasAction)
			{
				try
				{
					planRelease.InvokeAction(planId);
				}
				catch (Exception exception)
				{
					RunLog.Warning(exception, PathfindFailed, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Ipc\\NavexPathfindIPC.cs");
				}
			}
		}
	}

	private static List<Vector3> WaypointsWithStart(Vector3 start, List<Vector3> waypoints, bool treatEmptyAsAtDestination)
	{
		if ((waypoints == null || waypoints.Count == 0) && !treatEmptyAsAtDestination)
		{
			return new List<Vector3>();
		}
		List<Vector3> result = new List<Vector3>((waypoints?.Count ?? 0) + 1) { start };
		if (waypoints != null)
		{
			result.AddRange(waypoints);
		}
		return result;
	}
}
