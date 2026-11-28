using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Ipc;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal static class StuckDetector
{
	internal const float StuckMoveThresholdMeters = 1.5f;

	internal const int IdleStallTimeoutMs = 8000;

	internal const int NavWedgeTimeoutMs = 3000;

	internal const float ProgressEpsilonMeters = 1f;

	internal const int FalseStartMs = 1500;

	internal const float OffMeshProbeMeters = 5f;

	private const float UnderWorldClearanceMeters = 10f;

	internal const int OffMeshConfirmMs = 1000;

	internal const int AirborneFreezeMs = 2000;

	private const float AirborneFreezeMeters = 0.25f;

	internal static bool IsPositionFrozenLegit()
	{
		ICondition condition = Svc.Condition;
		if (!condition[ConditionFlag.Casting] && !condition[ConditionFlag.Casting87] && !condition[ConditionFlag.Mounting] && !condition[ConditionFlag.Mounting71] && !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51] && !condition[ConditionFlag.OccupiedInCutSceneEvent] && !condition[ConditionFlag.WatchingCutscene])
		{
			return condition[ConditionFlag.WatchingCutscene78];
		}
		return true;
	}

	internal static bool IsOffMesh()
	{
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		ICondition condition = Svc.Condition;
		if (condition[ConditionFlag.InFlight] || condition[ConditionFlag.Swimming] || condition[ConditionFlag.Diving] || condition[ConditionFlag.Jumping] || condition[ConditionFlag.Jumping61] || condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51])
		{
			return false;
		}
		NavmeshIPC instance = NavmeshIPC.Instance;
		if (!instance.IsReady())
		{
			return false;
		}
		Vector3 position = localPlayer.Position;
		if (instance.NearestPointReachable(position).HasValue)
		{
			return false;
		}
		if (!instance.NearestPoint(position).HasValue)
		{
			return true;
		}
		Vector3? vector = instance.HighestFloor(position, allowUnlandable: false, 5f);
		if (vector.HasValue)
		{
			return vector.GetValueOrDefault().Y - position.Y > 10f;
		}
		return false;
	}

	internal static Func<bool> MoveStallAbort(string label)
	{
		MoveStallTracker tracker = new MoveStallTracker();
		return () =>
		{
			StallKind stallKind = tracker.Check();
			if (stallKind == StallKind.None)
			{
				return false;
			}
			RunLog.Info($"{label} stalled ({stallKind}); aborting the move", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\StuckDetector.cs");
			return true;
		};
	}

	internal static Func<bool> IdleStallAbort(int timeoutMs)
	{
		Vector3? anchor = null;
		long idleSinceMs = Environment.TickCount64;
		return () =>
		{
			IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
			if (localPlayer == null)
			{
				return false;
			}
			long tickCount = Environment.TickCount64;
			Vector3 position = localPlayer.Position;
			if (!anchor.HasValue || Vector3.Distance(anchor.Value, position) > 1.5f || NavmeshIPC.Instance.IsBusy() || IsPositionFrozenLegit())
			{
				anchor = position;
				idleSinceMs = tickCount;
				return false;
			}
			return tickCount - idleSinceMs >= timeoutMs;
		};
	}

	internal static Func<bool> AirborneFreezeAbort(string label)
	{
		Vector3? anchor = null;
		long frozenSinceMs = Environment.TickCount64;
		return () =>
		{
			long tickCount = Environment.TickCount64;
			IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
			if (localPlayer == null || !Svc.Condition[ConditionFlag.InFlight])
			{
				anchor = null;
				frozenSinceMs = tickCount;
				return false;
			}
			Vector3 position = localPlayer.Position;
			if (!anchor.HasValue || Vector3.Distance(anchor.Value, position) > 0.25f)
			{
				anchor = position;
				frozenSinceMs = tickCount;
				return false;
			}
			if (tickCount - frozenSinceMs < 2000)
			{
				return false;
			}
			RunLog.Info($"{label} froze in the air for {2000}ms at {position}; aborting the descent", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\StuckDetector.cs");
			return true;
		};
	}
}
