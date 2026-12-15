using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class GateAdvance : IAdvanceStrategy
{
	private const string Scope = "dungeon-gate";

	private const int GateAnswerMs = 45000;

	private const int AnswerPollMs = 200;

	private const int LeftHint = 1;

	private const int RightHint = 2;

	private const int CentreHint = 3;

	public static readonly GateAdvance Instance = new GateAdvance();

	private static ReadOnlySpan<uint> Answers => new uint[5] { 6998u, 9365u, 6999u, 6978u, 6979u };

	private GateAdvance()
	{
	}

	public async Task<AdvanceOutcome> Run(AutoCommon.DungeonContext context)
	{
		List<IGameObject> list = DungeonField.LeftToRight(DungeonField.AdvanceObjects(context.Profile));
		if (list.Count == 0)
		{
			return AdvanceOutcome.Of(AdvanceResult.NotReady);
		}
		int num = Pick(context, list, out string reason);
		IGameObject gameObject = list[num];
		ulong gateId = gameObject.GameObjectId;
		uint gateBaseId = gameObject.BaseId;
		Vector3 gatePosition = gameObject.Position;
		context.Diag($"{"dungeon-gate"}: {list.Count} gate(s) left to right {Describe(list)}; taking #{num + 1} ({reason}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		context.Status = "Opening a gate";
		HashSet<ulong> before = DungeonField.EventObjectIds();
		if (!(await context.Delay(HumanAction.OpenCoffer, "dungeon-gate")))
		{
			return AdvanceOutcome.Of(AdvanceResult.Cancelled);
		}
		long since = TreasureMessageWatcher.Now;
		bool promptBefore = context.PromptOpen();
		context.Diag($"dungeon-scan: at gate {gateBaseId} before interaction in round {context.Dungeon.Round}; {context.DescribeEnemyScan()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		bool fieldBusyBefore = context.FieldBusy();
		bool interacted = await context.Interact(() => Svc.Objects.SearchById(gateId), $"gate {gateId:X}", TakenOrHeld, "dungeon-gate", raised: true);
		context.Diag($"dungeon-scan: gate {gateBaseId} interaction sequence returned {interacted}; fieldBusy {context.FieldBusy()} (before {fieldBusyBefore}); {context.DescribeEnemyScan()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		if (!interacted && !Taken())
		{
			context.Warn($"{"dungeon-gate"}: could not use gate {gateBaseId}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
			return AdvanceOutcome.Of(AdvanceResult.Failed);
		}
		if (!Taken())
		{
			context.Diag($"{"dungeon-gate"}: the gate holds the character with no cast or message yet; waiting up to {45}s for its answer.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		}
		long deadline = Environment.TickCount64 + 45000;
		while (!context.Cancelled && Environment.TickCount64 < deadline && !Answered(context, since) && !context.Zoning && context.InDungeon)
		{
			bool fieldBusy = context.FieldBusy();
			if (fieldBusy != fieldBusyBefore)
			{
				context.Diag($"dungeon-scan: fieldBusy changed to {fieldBusy} while waiting for gate {gateBaseId}, +{Environment.TickCount64 - since}ms after the interaction; {context.DescribeEnemyScan()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
				fieldBusyBefore = fieldBusy;
			}
			context.ConfirmPrompt("dungeon-gate", interacted: true, promptBefore);
			await context.DelayMs(200);
		}
		if (context.Cancelled)
		{
			return AdvanceOutcome.Of(AdvanceResult.Cancelled);
		}
		if (context.TryGetMessage(Answers, since, out var answer))
		{
			context.Diag($"dungeon-gate-diag: answer {answer.Id} {DungeonLogMessages.NameOf(answer.Id)} arrived +{answer.AtMs - since}ms after starting the gate interaction, observed at +{Environment.TickCount64 - since}ms, params {DescribeMessage(answer)}; {context.DescribeTransitionState()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		}
		else
		{
			context.Diag($"dungeon-gate-diag: no answer message after +{Environment.TickCount64 - since}ms; interacted {interacted}, fieldBusy {context.FieldBusy()}; {context.DescribeTransitionState()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		}
		if (context.TryGetMessage(DungeonLogMessages.GateOpened, since, out var message))
		{
			int num2 = ((message.TryGetParameter(0, out var value) && value > 0) ? (value + 1) : (context.Dungeon.Round + 1));
			context.Diag($"{"dungeon-gate"}: the gate opened ({DungeonLogMessages.NameOf(message.Id)}), on to chamber {num2}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
			return new AdvanceOutcome(AdvanceResult.NextRound, num2, gateBaseId, gatePosition, before, since);
		}
		if (context.MessageSince(6999u, since) || context.Zoning || !context.InDungeon)
		{
			context.Diag($"dungeon-gate: the gate was a trap; the game sends the character out (trapMessage {context.MessageSince(6999u, since)}). {context.DescribeTransitionState()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
			return AdvanceOutcome.Of(AdvanceResult.Expelled);
		}
		if (context.MessageSince(6978u, since) || context.MessageSince(6979u, since))
		{
			context.Diag($"dungeon-gate: the gate is not ready yet (locked {context.MessageSince(6978u, since)}, shut {context.MessageSince(6979u, since)}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
			return AdvanceOutcome.Of(AdvanceResult.NotReady);
		}
		context.Warn($"{"dungeon-gate"}: no answer from the gate within {45}s (interacted {interacted}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Dungeon\\GateAdvance.cs");
		return AdvanceOutcome.Of(AdvanceResult.Failed);
		bool Taken()
		{
			if (!Answered(context, since) && !context.PromptOpen() && !Svc.Condition[ConditionFlag.Casting])
			{
				return context.MessageSince(6997u, since);
			}
			return true;
		}
		bool TakenOrHeld()
		{
			if (!Taken())
			{
				if (GenericHelpers.IsOccupied())
				{
					return !NpcInteraction.TalkOpen();
				}
				return false;
			}
			return true;
		}
	}

	private static bool Answered(AutoCommon.DungeonContext context, long since)
	{
		TreasureMessage message;
		return context.TryGetMessage(Answers, since, out message);
	}

	private static string DescribeMessage(TreasureMessage message)
	{
		string[] values = new string[3];
		for (int i = 0; i < values.Length; i++)
		{
			values[i] = (message.TryGetParameter(i, out var value) ? value.ToString() : "-");
		}
		return string.Join(",", values);
	}

	private static int Pick(AutoCommon.DungeonContext context, List<IGameObject> gates, out string reason)
	{
		Configuration config = context.Config;
		if (config.DungeonFollowGateHint && context.TryGetMessage(DungeonLogMessages.GateGlowHints, context.Dungeon.RoundStartedAtMs, out var message) && message.TryGetParameter(0, out var value))
		{
			int? num = HintedIndex(value, gates.Count);
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				reason = $"the game lit gate {value}";
				return valueOrDefault;
			}
		}
		GatePolicy gatePolicy = config.GatePolicyFor(context.Profile.Key);
		reason = $"policy {gatePolicy}";
		return gatePolicy switch
		{
			GatePolicy.Left => 0, 
			GatePolicy.Right => gates.Count - 1, 
			_ => Random.Shared.Next(gates.Count), 
		};
	}

	private static int? HintedIndex(int side, int count)
	{
		switch (side)
		{
		case 3:
			if (count != 3)
			{
				break;
			}
			return 1;
		case 1:
			return 0;
		case 2:
			return count - 1;
		}
		return null;
	}

	private static string Describe(List<IGameObject> gates)
	{
		string[] array = new string[gates.Count];
		for (int i = 0; i < gates.Count; i++)
		{
			Vector3 position = gates[i].Position;
			array[i] = $"{gates[i].BaseId}@({position.X:F1}, {position.Z:F1})";
		}
		return string.Join(", ", array);
	}
}
