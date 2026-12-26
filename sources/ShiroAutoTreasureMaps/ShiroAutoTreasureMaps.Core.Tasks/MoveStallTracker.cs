using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Ipc;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class MoveStallTracker
{
	private const int IdleStallMs = 8000;

	private const int NoProgressStallMs = 12000;

	private const float ProgressMeters = 1.5f;

	private Vector3? anchor;

	private long noProgressSinceMs = Environment.TickCount64;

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
		NavexIPC instance = NavexIPC.Instance;
		bool running = instance.IsRunning();
		bool busy = running || instance.IsPathfinding();
		bool frozenLegit = StuckDetector.IsPositionFrozenLegit();
		if (frozenLegit || busy)
		{
			idleSinceMs = tickCount;
		}
		else if (tickCount - idleSinceMs >= IdleStallMs)
		{
			return StallKind.Idle;
		}
		if (frozenLegit || !running)
		{
			noProgressSinceMs = tickCount;
			anchor = position;
			return StallKind.None;
		}
		if (!anchor.HasValue || Vector3.Distance(anchor.Value, position) > ProgressMeters)
		{
			anchor = position;
			noProgressSinceMs = tickCount;
			return StallKind.None;
		}
		if (tickCount - noProgressSinceMs < NoProgressStallMs)
		{
			return StallKind.None;
		}
		return StallKind.NavWedge;
	}
}
