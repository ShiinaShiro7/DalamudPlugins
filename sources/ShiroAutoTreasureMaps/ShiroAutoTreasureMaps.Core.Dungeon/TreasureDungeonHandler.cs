using System;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Tasks;
using Dalamud.Game.ClientState.Objects.Types;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal abstract class TreasureDungeonHandler
{
	private const int TrapCofferGraceMs = 10000;

	public abstract DungeonProfile Profile { get; }

	protected abstract IAdvanceStrategy Advance { get; }

	protected abstract ITransitStrategy Transit { get; }

	public virtual Task OpenCoffer(AutoCommon.DungeonContext context, IGameObject coffer)
	{
		return context.OpenCoffer(coffer);
	}

	public virtual Task Fight(AutoCommon.DungeonContext context)
	{
		return context.FightField();
	}

	public virtual Task AnswerLure(AutoCommon.DungeonContext context)
	{
		return context.AnswerLure();
	}

	public virtual Task SettleLoot(AutoCommon.DungeonContext context)
	{
		return context.SettleLoot();
	}

	public virtual Task<bool> Leave(AutoCommon.DungeonContext context)
	{
		return context.LeaveDuty();
	}

	public Task<AdvanceOutcome> AdvanceRound(AutoCommon.DungeonContext context)
	{
		return Advance.Run(context);
	}

	public Task<bool> TransitRound(AutoCommon.DungeonContext context, AdvanceOutcome advance)
	{
		return Transit.Run(context, advance);
	}

	public virtual bool MoreRounds(DungeonInProgress dungeon)
	{
		return !dungeon.FinalRound;
	}

	public virtual bool ReadyToAdvance(DungeonInProgress dungeon)
	{
		long tickCount = Environment.TickCount64;
		if (tickCount < dungeon.AdvanceNotBeforeMs)
		{
			return false;
		}
		if (dungeon.LastTrapCofferInteractionAtMs > 0 && tickCount - dungeon.LastTrapCofferInteractionAtMs < TrapCofferGraceMs)
		{
			return false;
		}
		if (dungeon.CofferInteractionsThisRound <= 0 && (Profile.Kind != DungeonKind.Slot || dungeon.Round != 0))
		{
			return tickCount - dungeon.LastBusyAtMs >= 10000;
		}
		return true;
	}
}
