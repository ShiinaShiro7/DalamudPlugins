using System;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using clib.TaskSystem;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public sealed class AutoReturnToInn(string postRunCommands) : AutoCommon
{
	private const float InnkeeperArrivalMeters = 3.5f;

	private const float InnkeeperReachMeters = 5f;

	private const float InnkeeperStepToleranceMeters = 2.5f;

	private const int EnterInnTimeoutMs = 60000;

	private const int ApproachWatchdogMs = 25000;

	private const int InteractWatchdogMs = 8000;

	private const int DialogPollMs = 250;

	private const int InteractRetryMs = 500;

	private readonly string postRunCommands = postRunCommands;

	protected override async Task Execute()
	{
		await SendPostRunCommandsWhenSafe();
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		CityInn inn = GrandCompanyInns.ForPlayer();
		string cityName = TerritoryNames.Of(inn.CityTerritoryId);
		Diag($"Return to inn: {cityName} ({inn.CityTerritoryId}), innkeeper {inn.InnkeeperBaseId}, inn room territory {inn.InnTerritoryId}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		if (Svc.ClientState.TerritoryType == inn.InnTerritoryId)
		{
			Diag("Return to inn: already inside the inn room.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
			return;
		}
		Svc.Chat.Print("[ATM] Run complete. Retiring to the inn in " + cityName + ".");
		await HoldCombatMovementAndSettle("inn");
		try
		{
			bool arrived = await TravelTo(inn.CityTerritoryId, inn.InnkeeperPosition, 3.5f);
			if (CancelToken.IsCancellationRequested)
			{
				return;
			}
			if (!arrived && Svc.ClientState.TerritoryType != inn.CityTerritoryId)
			{
				Warn("Return to inn: could not reach " + cityName + "; staying where the run ended.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
				return;
			}
			if (Svc.Condition[ConditionFlag.Mounted])
			{
				await SafeDismount("inn-dismount");
			}
			await EnterInn(inn, cityName);
		}
		finally
		{
			ReleaseCombatMovement("inn");
		}
	}

	private async Task SendPostRunCommandsWhenSafe()
	{
		if (string.IsNullOrWhiteSpace(postRunCommands))
		{
			return;
		}
		try
		{
			if (await WaitUntilSafeToFinish("inn-commands"))
			{
				await SendPostRunCommands(postRunCommands);
			}
			else if (!CancelToken.IsCancellationRequested)
			{
				Warn($"Return to inn: chat commands skipped, no safe moment (combat, casting, or a zone change) within {20}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
			}
		}
		finally
		{
			ReleaseCombatMovement("inn-commands");
		}
	}

	private async Task EnterInn(CityInn inn, string cityName)
	{
		Status = "Entering the inn in " + cityName;
		long deadline = Environment.TickCount64 + 60000;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (Svc.ClientState.TerritoryType == inn.InnTerritoryId)
			{
				Diag("Return to inn: reached the inn room.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
				return;
			}
			if (DialogDriver.AdvanceAccepting())
			{
				await DelayMs(250);
				continue;
			}
			IGameObject gameObject = FindByBaseId(inn.InnkeeperBaseId);
			if (gameObject != null)
			{
				IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
				if (localPlayer != null)
				{
					Vector3 position = gameObject.Position;
					float num = Vector3.Distance(localPlayer.Position, position);
					if (num > 5f)
					{
						await ApproachInnkeeper(position, num);
					}
					else
					{
						await TalkToInnkeeper(gameObject);
					}
					continue;
				}
			}
			await DelayMs(250);
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn("Return to inn: timed out before entering the inn room.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		}
	}

	private async Task ApproachInnkeeper(Vector3 innkeeperPosition, float distance)
	{
		Diag($"Return to inn: walking up to the innkeeper, {distance:F1}m away.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		MoveOp approach = new MoveOp((MoveOp move) => move.MoveInZone(innkeeperPosition, MovementConfig.Default.WithTolerance(2.5f), null));
		await RunCancellable(approach, 25000, "inn-approach", StuckDetector.MoveStallAbort("inn-approach"));
		Exception fault = approach.Fault;
		if (fault != null)
		{
			Diag("Return to inn: the walk to the innkeeper faulted: " + fault.Message + "; retrying", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		}
	}

	private async Task TalkToInnkeeper(IGameObject innkeeper)
	{
		Diag("Return to inn: talking to the innkeeper.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		MoveOp interact = new MoveOp((MoveOp move) => move.Interact(innkeeper, DialogDriver.AnyOpen, UiSkipOptions.Talk));
		await RunCancellable(interact, 8000, "inn-interact");
		Exception fault = interact.Fault;
		if (fault != null)
		{
			Diag("Return to inn: talking to the innkeeper failed: " + fault.Message + "; retrying", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoReturnToInn.cs");
		}
		await DelayMs(500);
	}

	private static IGameObject? FindByBaseId(uint baseId)
	{
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.BaseId == baseId)
			{
				return gameObject;
			}
		}
		return null;
	}
}
