using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Ipc;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class MoveStallTracker
{
	private Vector3? anchor;

	private Vector3? target;

	private float bestTargetDistance = float.MaxValue;

	private int lastWaypointCount;

	private bool followedOnce;

	private bool pathInterrupted;

	private long navWedgeSinceMs = Environment.TickCount64;

	private long idleSinceMs = Environment.TickCount64;

	public StallKind Check()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return StallKind.None;
		}
		long tickCount = Environment.TickCount64;
		Vector3 position = localPlayer.Position;
		NavmeshIPC instance = NavmeshIPC.Instance;
		bool flag = instance.IsRunning();
		bool flag2 = flag || instance.IsPathfinding();
		bool flag3 = StuckDetector.IsPositionFrozenLegit();
		if (flag3 | flag2)
		{
			idleSinceMs = tickCount;
		}
		else if (tickCount - idleSinceMs >= 8000)
		{
			return StallKind.Idle;
		}
		if (flag3)
		{
			navWedgeSinceMs = tickCount;
			anchor = position;
			return StallKind.None;
		}
		if (!flag)
		{
			if (followedOnce)
			{
				pathInterrupted = true;
			}
			if (!followedOnce || !flag2)
			{
				navWedgeSinceMs = tickCount;
			}
			return StallKind.None;
		}
		followedOnce = true;
		int num = instance.NumWaypoints();
		if ((num == -1) ? DisplacedFromAnchor(position) : ClosedOnWaypoint(instance, num, position))
		{
			navWedgeSinceMs = tickCount;
			return StallKind.None;
		}
		if (tickCount - navWedgeSinceMs < 3000)
		{
			return StallKind.None;
		}
		return StallKind.NavWedge;
	}

	private bool DisplacedFromAnchor(Vector3 position)
	{
		Vector3? vector = anchor;
		if (vector.HasValue && Vector3.Distance(anchor.Value, position) <= 1.5f)
		{
			return false;
		}
		anchor = position;
		return true;
	}

	private bool ClosedOnWaypoint(NavmeshIPC navmesh, int waypointCount, Vector3 position)
	{
		Vector3? vector = target;
		bool flag = vector.HasValue && !pathInterrupted && waypointCount < lastWaypointCount;
		vector = target;
		bool flag2 = !vector.HasValue || pathInterrupted || waypointCount > lastWaypointCount;
		if (flag | flag2)
		{
			pathInterrupted = false;
			lastWaypointCount = waypointCount;
			target = navmesh.CurrentWaypoint();
			vector = target;
			float num;
			if (vector.HasValue)
			{
				Vector3 valueOrDefault = vector.GetValueOrDefault();
				num = Vector3.Distance(position, valueOrDefault);
			}
			else
			{
				num = float.MaxValue;
			}
			bestTargetDistance = num;
			vector = target;
			if (!vector.HasValue)
			{
				return DisplacedFromAnchor(position);
			}
			return flag;
		}
		vector = target;
		if (!vector.HasValue)
		{
			return DisplacedFromAnchor(position);
		}
		float num2 = Vector3.Distance(position, target.Value);
		if (num2 >= bestTargetDistance - 1f)
		{
			return false;
		}
		bestTargetDistance = num2;
		return true;
	}
}
