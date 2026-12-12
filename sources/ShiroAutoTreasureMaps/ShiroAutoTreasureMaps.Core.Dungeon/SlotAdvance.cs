using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class SlotAdvance : IAdvanceStrategy
{
	private const string Scope = "dungeon-slot";

	private const int SpinAnswerMs = 10000;

	public static readonly SlotAdvance Instance = new SlotAdvance();

	private static ReadOnlySpan<uint> Spun => new uint[3] { 11268u, 11267u, 9356u };

	private SlotAdvance()
	{
	}

	public async Task<AdvanceOutcome> Run(AutoCommon.DungeonContext context)
	{
		List<IGameObject> list = DungeonField.AdvanceObjects(context.Profile);
		if (list.Count == 0)
		{
			return AdvanceOutcome.Of(AdvanceResult.NotReady);
		}
		IGameObject gameObject = list[0];
		ulong machineId = gameObject.GameObjectId;
		uint machineBaseId = gameObject.BaseId;
		Vector3 position = gameObject.Position;
		context.Status = "Drawing the next round";
		if (!(await context.Delay(HumanAction.OpenCoffer, "dungeon-slot")))
		{
			return AdvanceOutcome.Of(AdvanceResult.Cancelled);
		}
		long since = TreasureMessageWatcher.Now;
		bool promptBefore = context.PromptOpen();
		bool interacted = await context.Interact(() => Svc.Objects.SearchById(machineId), $"machine {machineId:X}", () => context.TryGetMessage(Spun, since, out var _) || context.PromptOpen(), "dungeon-slot");
		context.ConfirmPrompt("dungeon-slot", interacted, promptBefore);
		await context.WaitUntil(() => context.TryGetMessage(Spun, since, out var _) || context.Zoning || !context.InDungeon, 10000, "slot spin");
		if (context.Cancelled)
		{
			return AdvanceOutcome.Of(AdvanceResult.Cancelled);
		}
		if (context.TryGetMessage(Spun, since, out var message))
		{
			int num = context.Dungeon.Round + 1;
			context.Diag($"{"dungeon-slot"}: the machine answered {DungeonLogMessages.NameOf(message.Id)}; draw {num} of {context.Profile.Rounds}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\SlotAdvance.cs");
			return new AdvanceOutcome(AdvanceResult.NextRound, num, machineBaseId, position, DungeonField.EventObjectIds(), since);
		}
		if (context.Zoning || !context.InDungeon)
		{
			return AdvanceOutcome.Of(AdvanceResult.Expelled);
		}
		context.Warn($"{"dungeon-slot"}: the machine did not start within {10}s (interacted {interacted}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\SlotAdvance.cs");
		return AdvanceOutcome.Of(AdvanceResult.Failed);
	}
}
