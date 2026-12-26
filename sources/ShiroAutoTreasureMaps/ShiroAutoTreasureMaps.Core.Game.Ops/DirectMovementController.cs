// Movement-input hooking logic adapted from Navex, copyright (c) 2026 AtmoOmen.
// See THIRD_PARTY_NOTICES.txt for the BSD license text.
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Hooking;
using Dalamud.Utility.Signatures;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace ShiroAutoTreasureMaps.Core.Game.Ops;

internal static class DirectMovement
{
	private const float ArriveWithinMeters = 0.35f;

	private static DirectMovementController controller;

	private static bool unavailable;

	public static bool MoveAlong(List<Vector3> waypoints)
	{
		if (unavailable || waypoints == null || waypoints.Count == 0)
		{
			return false;
		}
		try
		{
			if (controller == null)
			{
				controller = new DirectMovementController();
			}
			controller.MoveAlong(waypoints, ArriveWithinMeters);
			return true;
		}
		catch (Exception exception)
		{
			unavailable = true;
			RunLog.Warning(exception, "Direct movement input is unavailable; falling back to Navex navigation.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Ops\\DirectMovementController.cs");
			return false;
		}
	}

	public static void Stop()
	{
		controller?.Stop();
	}

	public static void Dispose()
	{
		controller?.Dispose();
		controller = null;
	}
}

internal unsafe sealed class DirectMovementController : IDisposable
{
	private delegate bool RMIWalkIsInputEnabled(void* self);

	private delegate void RMIWalkDelegate(void* self, float* sumLeft, float* sumForward, float* sumTurnLeft, byte* haveBackwardOrStrafe, byte* a6, byte bAdditiveUnk);

	[Signature("E8 ?? ?? ?? ?? 84 C0 75 10 38 43 3C")]
	private readonly RMIWalkIsInputEnabled rmiWalkIsInputEnabled1 = null!;

	[Signature("E8 ?? ?? ?? ?? 84 C0 75 03 88 47 3F")]
	private readonly RMIWalkIsInputEnabled rmiWalkIsInputEnabled2 = null!;

	[Signature("E8 ?? ?? ?? ?? 80 7B 3E 00 48 8D 3D", DetourName = nameof(RMIWalkDetour))]
	private readonly Hook<RMIWalkDelegate> rmiWalkHook = null!;

	private readonly object syncRoot = new object();

	private Vector3[] waypoints = Array.Empty<Vector3>();

	private int currentIndex;

	private float precision = 0.35f;

	private bool active;

	public DirectMovementController()
	{
		Plugin.GameInteropProvider.InitializeFromAttributes(this);
		if (rmiWalkHook == null)
		{
			throw new InvalidOperationException("The walk input hook could not be created.");
		}
	}

	public void Dispose()
	{
		Stop();
		rmiWalkHook?.Dispose();
	}

	public void MoveAlong(List<Vector3> points, float arriveWithin)
	{
		lock (syncRoot)
		{
			waypoints = points.ToArray();
			currentIndex = 0;
			precision = MathF.Max(0.05f, arriveWithin);
			active = waypoints.Length != 0;
		}
		if (active)
		{
			rmiWalkHook.Enable();
		}
	}

	public void Stop()
	{
		lock (syncRoot)
		{
			active = false;
			waypoints = Array.Empty<Vector3>();
			currentIndex = 0;
		}
		if (rmiWalkHook.IsEnabled)
		{
			rmiWalkHook.Disable();
		}
	}

	private void RMIWalkDetour(void* self, float* sumLeft, float* sumForward, float* sumTurnLeft, byte* haveBackwardOrStrafe, byte* a6, byte bAdditiveUnk)
	{
		rmiWalkHook.Original(self, sumLeft, sumForward, sumTurnLeft, haveBackwardOrStrafe, a6, bAdditiveUnk);
		if (!HasActivePath() || bAdditiveUnk != 0 || !rmiWalkIsInputEnabled1(self) || !rmiWalkIsInputEnabled2(self) || *sumLeft != 0f || *sumForward != 0f || *sumTurnLeft != 0f)
		{
			return;
		}
		var player = Svc.Objects.LocalPlayer;
		if (player == null || !TryGetTarget(player.Position, out var target))
		{
			return;
		}
		Vector3 toTarget = target - player.Position;
		float horizontalSquared = toTarget.X * toTarget.X + toTarget.Z * toTarget.Z;
		if (horizontalSquared <= 1e-8f)
		{
			return;
		}
		float targetDirection = MathF.Atan2(toTarget.X, toTarget.Z);
		float referenceDirection = ReferenceDirection(self, player.Rotation);
		float relativeDirection = targetDirection - referenceDirection;
		*sumLeft = MathF.Sin(relativeDirection);
		*sumForward = MathF.Cos(relativeDirection);
		*haveBackwardOrStrafe = 0;
	}

	private bool HasActivePath()
	{
		lock (syncRoot)
		{
			return active;
		}
	}

	private bool TryGetTarget(Vector3 position, out Vector3 target)
	{
		lock (syncRoot)
		{
			while (active && currentIndex < waypoints.Length)
			{
				target = waypoints[currentIndex];
				Vector3 delta = target - position;
				float horizontalSquared = delta.X * delta.X + delta.Z * delta.Z;
				if (horizontalSquared > precision * precision)
				{
					return true;
				}
				currentIndex++;
			}
			active = false;
		}
		target = default;
		return false;
	}

	private static float ReferenceDirection(void* walkController, float playerRotation)
	{
		var cameraManager = CameraManager.Instance();
		if (cameraManager == null)
		{
			return playerRotation;
		}
		FFXIVClientStructs.FFXIV.Client.Game.Camera* camera = (FFXIVClientStructs.FFXIV.Client.Game.Camera*)cameraManager->GetActiveCamera();
		if (camera == null)
		{
			return playerRotation;
		}
		bool cameraOrientationActive = ((PlayerMoveControllerWalkInput*)walkController)->IsCameraOrientationActive;
		bool legacyMode = Svc.GameConfig.UiControl.TryGetUInt("MoveMode", out var mode) && mode == 1;
		if (!cameraOrientationActive && (!legacyMode || camera->ZoomMode == FFXIVClientStructs.FFXIV.Client.Game.CameraZoomMode.FirstPerson))
		{
			return playerRotation;
		}
		return camera->DirH + MathF.PI;
	}

	[StructLayout(LayoutKind.Explicit, Size = 320)]
	private struct PlayerMoveControllerWalkInput
	{
		[FieldOffset(63)]
		public bool IsCameraOrientationActive;
	}
}
