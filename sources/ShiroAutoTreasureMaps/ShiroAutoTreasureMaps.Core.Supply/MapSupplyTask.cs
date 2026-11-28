using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Tasks;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Supply;

internal abstract class MapSupplyTask : AutoCommon
{
	private const int PlayerReadyWaitMs = 15000;

	public MapSupplyAnswer Answer { get; private set; } = MapSupplyAnswer.Cancelled;

	public Exception? Fault { get; private set; }

	protected sealed override async Task Execute()
	{
		try
		{
			Answer = await Supply();
		}
		catch (OperationCanceledException)
		{
			Answer = MapSupplyAnswer.Cancelled;
		}
		catch (Exception fault)
		{
			Fault = fault;
			Answer = MapSupplyAnswer.Cancelled;
		}
		finally
		{
			ReleaseCombatMovement("supply");
		}
	}

	protected abstract Task<MapSupplyAnswer> Supply();

	protected async Task FreeForDecipher(string scope)
	{
		await FightOffAttackers(scope);
		if (Svc.Condition[ConditionFlag.Mounted])
		{
			await SafeDismount(scope + "-dismount");
		}
		if (!NpcInteraction.PlayerReady())
		{
			await WaitUntilTimed(NpcInteraction.PlayerReady, 15000, scope + " player ready");
		}
	}
}
