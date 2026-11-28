using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Ipc;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using Lumina.Excel.Sheets;
using clib.Enums;
using clib.Extensions;
using clib.Services;
using clib.TaskSystem;
using clib.Utils;

namespace ShiroAutoTreasureMaps.Core.Tasks;

internal sealed class MoveOp(Func<MoveOp, Task> body) : AutoTask
{
	private const float DefaultArriveMeters = 3f;

	private const float TeleportCastCompleteSeconds = 5f;

	private const uint DismountGeneralActionId = 23u;

	private const uint FlyingMountRouletteGeneralActionId = 24u;

	private const int InteractAttempts = 5;

	private const string SelectStringAddon = "SelectString";

	private const string AethernetAddon = "TelepotTown";

	private const string TalkAddon = "Talk";

	public Exception? Fault { get; private set; }

	private static NavmeshIPC Navmesh => NavmeshIPC.Instance;

	private static IPlayerCharacter? Player => ECommons.DalamudServices.Svc.Objects.LocalPlayer;

	protected override async Task Execute()
	{
		try
		{
			await body(this);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception fault)
		{
			Fault = fault;
		}
	}

	public Task MoveInZone(Vector3 destination, MovementConfig config, Func<bool>? stopCondition)
	{
		return Navigate(destination, config, stopCondition);
	}

	public async Task DiveInZone(Vector3 destination, float tolerance, Func<bool>? stopCondition)
	{
		NavmeshIPC navmesh = NavmeshIPC.Instance;
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		Task<List<Vector3>> pending = ((localPlayer != null) ? NavmeshPathfindIPC.Instance.Pathfind(localPlayer.Position, destination, fly: true) : null);
		if (pending == null)
		{
			throw new InvalidOperationException("the pathfinder did not take the route request");
		}
		await WaitUntil(() => pending.IsCompleted, "DiveRoute");
		if (pending.IsCompletedSuccessfully)
		{
			List<Vector3> result = pending.Result;
			if (result != null && result.Count > 0)
			{
				using (new OnDispose(StopOwnedPath))
				{
					navmesh.MoveAlong(result, fly: true);
					await NextFrame();
					await WaitWhile(() =>
					{
						if (!AutoCommon.WithinReach(destination, tolerance))
						{
							Func<bool>? func = stopCondition;
							if (func == null || !func())
							{
								return navmesh.IsRunning();
							}
						}
						return false;
					}, "Dive");
				}
				return;
			}
		}
		throw new InvalidOperationException("the pathfinder has no route through the water");
	}

	public Task Teleport(uint territoryId, Vector3 destination, bool allowSameZoneTeleport)
	{
		return TeleportToTerritory(territoryId, destination, allowSameZoneTeleport);
	}

	public Task Aethernet(uint territoryId, Vector3 destination)
	{
		return UseAethernet(territoryId, destination);
	}

	public Task Interact(IGameObject gameObject, Func<bool>? waitUntil, UiSkipOptions skip)
	{
		return InteractWith(gameObject, waitUntil, skip);
	}

	public Task DismountNow()
	{
		return Dismount();
	}

	private async Task Navigate(Vector3 destination, MovementConfig config, Func<bool>? stopCondition)
	{
		await WaitUntil(() => IPlayerCharacterExtensions.get_Available(Player), "WaitingForPlayer");
		float tolerance = Math.Max(config.Tolerance.GetValueOrDefault(), Navmesh.Tolerance());
		if (Player.WithinRange(destination, tolerance))
		{
			return;
		}
		if (config.Movement.HasFlag(MovementOptions.Mount) || config.Movement.HasFlag(MovementOptions.Fly))
		{
			await Mount();
		}
		Status = "Waiting for Navmesh";
		await WaitUntil(() => Navmesh.IsReady() || Navmesh.BuildProgress() >= 0f, "WaitingForNavmesh");
		await WaitWhile(() => Navmesh.BuildProgress() >= 0f, "BuildingNavmesh");
		ErrorIf(!Navmesh.IsReady(), $"Could not load the navmesh for territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}");
		await WaitWhile(Navmesh.IsPathfinding, "WaitingForPathfinding");
		CancelToken.ThrowIfCancellationRequested();
		using (new OnDispose(StopOwnedPath))
		{
			bool fly = IPlayerCharacterExtensions.get_InFlight(Player) || (config.Movement.HasFlag(MovementOptions.Fly) && Control.CanFly);
			ErrorIf(!Navmesh.PathfindAndMoveCloseTo(destination, fly, config.Tolerance ?? 3f), $"Could not start pathfinding to {destination}");
			Status = $"Moving to {destination}";
			await NextFrame();
			await WaitWhile(() =>
			{
				if (!Player.WithinRange(destination, tolerance))
				{
					Func<bool>? func = stopCondition;
					if (func == null || !func())
					{
						return Navmesh.IsBusy();
					}
				}
				return false;
			}, "Navigate");
			if (stopCondition?.Invoke() ?? false)
			{
				await StopPathfinding();
			}
		}
		if (config.Movement.HasFlag(MovementOptions.Dismount) && Player.WithinRange(destination, tolerance))
		{
			await Dismount();
		}
	}

	private async Task TeleportToTerritory(uint territoryId, Vector3 destination, bool allowSameZoneTeleport)
	{
		if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != territoryId || allowSameZoneTeleport)
		{
			await StopPathfinding();
			await WaitWhile(() => IPlayerCharacterExtensions.get_IsUiFading(Player), "WaitingForUi");
			uint num = Coords.FindPrimaryAetheryte(Coords.FindClosestAetheryte(territoryId, destination).GetValueOrDefault());
			ErrorIf(num == 0, $"No unlocked aetheryte for territory {territoryId}");
			Aetheryte row = ECommons.DalamudServices.Svc.Data.GetExcelSheet<Aetheryte>().GetRow(num);
			if ((ECommons.DalamudServices.Svc.ClientState.TerritoryType != row.Territory.RowId) | allowSameZoneTeleport)
			{
				Status = $"Teleporting to {row.PlaceName.Value.Name}";
				await CastTeleport(num);
			}
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != territoryId)
			{
				await UseAethernet(territoryId, destination);
			}
			ErrorIf(ECommons.DalamudServices.Svc.ClientState.TerritoryType != territoryId, $"Failed to reach territory {territoryId}");
		}
	}

	private async Task CastTeleport(uint aetheryteId)
	{
		bool flag = false;
		while (!flag)
		{
			await StopPathfinding();
			await WaitWhile(() => IPlayerCharacterExtensions.get_IsBusy(Player), "WaitingForTeleport");
			CancelToken.ThrowIfCancellationRequested();
			ErrorIf(!ActionManagerExtensions.Teleport(aetheryteId, 0), $"Teleport to aetheryte {aetheryteId} was rejected");
			flag = await WaitForTeleportOutcome();
		}
	}

	private async Task<bool> WaitForTeleportOutcome()
	{
		bool sawCast = false;
		bool sawFade = false;
		while (true)
		{
			bool flag = IPlayerCharacterExtensions.get_IsUiFading(Player);
			bool flag2 = Player?.IsCasting ?? false;
			sawCast |= flag2;
			sawFade |= flag;
			if (sawFade && !flag)
			{
				await WaitUntil(() => GameMainExtensions.get_IsTerritoryLoaded() && IPlayerCharacterExtensions.get_Interactable(Player), "TeleportArrival");
				return true;
			}
			if (sawCast && !flag2 && !sawFade && ActionManagerExtensions.GetCastAction().Elapsed != 5f)
			{
				break;
			}
			await NextFrame();
		}
		return false;
	}

	private async Task UseAethernet(uint territoryId, Vector3 destination)
	{
		uint source = Coords.FindClosestAetheryte(ECommons.DalamudServices.Svc.ClientState.TerritoryType, Player.Position).GetValueOrDefault();
		uint target = Coords.FindClosestAetheryte(territoryId, destination).GetValueOrDefault();
		if (source == 0 || target == 0 || source == target)
		{
			return;
		}
		uint num = Coords.FindPrimaryAetheryte(source);
		if (num != 0 && num == Coords.FindPrimaryAetheryte(target))
		{
			if (Coords.FindAetheryte(source).id == 0L)
			{
				source = num;
			}
			Status = $"Riding the aethernet to territory {territoryId}";
			await ApproachAetheryte(source);
			bool isAetheryte = ECommons.DalamudServices.Svc.Data.GetExcelSheet<Aetheryte>().GetRow(source).IsAetheryte;
			await WaitForTravelMenu(isAetheryte ? "SelectString" : "TelepotTown");
			PacketDispatcherExtensions.TeleportToAethernet(source, target);
			await WaitUntilThenFalse(() => ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas], "AethernetTransition");
			await WaitUntil(() => ECommons.DalamudServices.Svc.ClientState.TerritoryType == territoryId && GameMainExtensions.get_IsTerritoryLoaded() && IPlayerCharacterExtensions.get_Interactable(Player), "AethernetArrival");
		}
	}

	private async Task ApproachAetheryte(uint aetheryteId)
	{
		var (objectId, vector) = Coords.FindAetheryte(aetheryteId);
		ErrorIf(objectId == 0, $"Aetheryte {aetheryteId} is not nearby");
		if (!Player.WithinRange(vector, InteractRange.Aetheryte.MaxDistance))
		{
			await Navigate(vector, MovementConfig.Default.WithTolerance(InteractRange.Aetheryte), null);
		}
		if (IPlayerCharacterExtensions.get_Mounted(Player))
		{
			await Dismount();
		}
		CancelToken.ThrowIfCancellationRequested();
		ErrorIf(!TargetSystemExtensions.InteractWith(objectId), $"Could not interact with aetheryte {aetheryteId}");
	}

	private async Task WaitForTravelMenu(string addonName)
	{
		while (!AddonReady(addonName))
		{
			CancelToken.ThrowIfCancellationRequested();
			AddonTalkExtensions.Progress();
			await NextFrame();
		}
	}

	private async Task InteractWith(IGameObject gameObject, Func<bool>? waitUntil, UiSkipOptions skip)
	{
		if (!gameObject.IsInInteractRange())
		{
			await Navigate(gameObject.Position, MovementConfig.Default.WithTolerance(InteractRange.EventObj), gameObject.IsInInteractRange);
		}
		Status = $"Interacting with {gameObject.Name}";
		await WaitWhile(() => IPlayerCharacterExtensions.get_IsJumping(Player), "WaitingToInteract");
		for (int attempt = 0; attempt < 5; attempt++)
		{
			if (TargetSystemExtensions.InteractWith(gameObject.GameObjectId))
			{
				if (waitUntil != null)
				{
					await WaitUntilSkipping(waitUntil, skip);
				}
				return;
			}
			await NextFrame();
		}
		Error($"Could not interact with {gameObject.Name} after {5} tries");
	}

	private async Task WaitUntilSkipping(Func<bool> condition, UiSkipOptions skip)
	{
		while (!condition())
		{
			CancelToken.ThrowIfCancellationRequested();
			if (skip.HasFlag(UiSkipOptions.Talk) && AddonReady("Talk"))
			{
				AddonTalkExtensions.Progress();
			}
			await NextFrame();
		}
	}

	private async Task Mount()
	{
		if (!IPlayerCharacterExtensions.get_CanMount(Player))
		{
			return;
		}
		Status = "Mounting";
		while (!IPlayerCharacterExtensions.get_Mounted(Player))
		{
			CancelToken.ThrowIfCancellationRequested();
			if (!IPlayerCharacterExtensions.get_IsBusy(Player) && !ActionManagerExtensions.IsActionInUse(ActionType.GeneralAction, 24u))
			{
				ActionManagerExtensions.UseAction(ActionType.GeneralAction, 24u);
			}
			await NextFrame();
		}
	}

	private async Task Dismount()
	{
		if (Player == null || !IPlayerCharacterExtensions.get_Mounted(Player))
		{
			return;
		}
		if (IPlayerCharacterExtensions.get_InFlight(Player))
		{
			Vector3? vector = Navmesh.NearestPointReachable(Player.Position);
			if (vector.HasValue)
			{
				Vector3 valueOrDefault = vector.GetValueOrDefault();
				await Navigate(valueOrDefault, MovementConfig.Everything, null);
			}
			else
			{
				RunLog.Warning($"No landable point near {Player.Position}; dismounting may fail", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\MoveOp.Travel.cs");
			}
		}
		Status = "Dismounting";
		while (IPlayerCharacterExtensions.get_Mounted(Player))
		{
			CancelToken.ThrowIfCancellationRequested();
			if (IPlayerCharacterExtensions.get_InFlight(Player) && !IPlayerCharacterExtensions.get_IsAirDismountable(Player))
			{
				ActionManagerExtensions.UseAction(ActionType.GeneralAction, 23u);
			}
			else if (IPlayerCharacterExtensions.get_InFlight(Player))
			{
				GameMainExtensions.ExecuteLocationCommand(LocationCommandFlag.Dismount, Player.Position, (int)IPlayerCharacterExtensions.get_PackedRotation(Player));
			}
			else
			{
				GameMainExtensions.ExecuteCommand(CommandFlag.Dismount, 1);
			}
			await NextFrame();
		}
	}

	private async Task StopPathfinding()
	{
		CancelToken.ThrowIfCancellationRequested();
		Navmesh.Stop();
		if (Navmesh.IsPathfinding())
		{
			await WaitWhile(Navmesh.IsPathfinding, "StopPathfinding");
			Navmesh.Stop();
		}
	}

	private static void StopOwnedPath()
	{
		NavmeshIPC.Instance.Stop();
	}

	private static bool AddonReady(string addonName)
	{
		return AtkUnitBaseExtensions.IsAddonReady(addonName);
	}
}
