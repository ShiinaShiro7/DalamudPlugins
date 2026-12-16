using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Game.Watchers;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed class DungeonInProgress(DungeonProfile profile)
{
	private readonly Dictionary<ulong, int> cofferInteractions = new Dictionary<ulong, int>();

	public DungeonProfile Profile { get; } = profile;

	public long StartedAtMs { get; } = Environment.TickCount64;

	public int ZoneEntry { get; } = DutyWatcher.ZoneEntry;

	public Dictionary<uint, int>? BagsBefore { get; set; }

	public bool CleanupBlocked { get; set; }

	public int Round { get; private set; } = (profile.Kind == DungeonKind.Gate) ? 1 : 0;

	public int RoundReached { get; private set; }

	public long RoundStartedAtMs { get; private set; } = Environment.TickCount64;

	public int CofferInteractionsThisRound { get; private set; }

	public long LastCofferInteractionAtMs { get; private set; }

	public long LastTrapCofferInteractionAtMs { get; private set; }

	public long LastBusyAtMs { get; set; } = Environment.TickCount64;

	public long AdvanceNotBeforeMs { get; set; }

	public bool FinalRound => Round >= Profile.Rounds;

	public bool LeaveRequested { get; set; }

	public bool LureNoticeShown { get; set; }

	public bool BonusNoticeShown { get; set; }

	public long LootNotBeforeMs { get; set; }

	public AdvanceOutcome? PendingTransit { get; set; }

	public int CofferInteractions(ulong cofferId)
	{
		return cofferInteractions.GetValueOrDefault(cofferId);
	}

	public void NoteCofferInteraction(ulong cofferId)
	{
		cofferInteractions[cofferId] = CofferInteractions(cofferId) + 1;
		CofferInteractionsThisRound++;
	}

	public void NoteCofferInteractionFinished(bool trapCoffer)
	{
		long now = Environment.TickCount64;
		LastCofferInteractionAtMs = now;
		if (trapCoffer)
		{
			LastTrapCofferInteractionAtMs = now;
		}
	}

	public void NoteRoundReached()
	{
		RoundReached = Math.Max(RoundReached, Round);
	}

	public void MarkFinalRound()
	{
		Round = Math.Max(Round, Profile.Rounds);
	}

	public void BeginRound(int round)
	{
		Round = round;
		RoundStartedAtMs = Environment.TickCount64;
		CofferInteractionsThisRound = 0;
		LastTrapCofferInteractionAtMs = 0L;
		AdvanceNotBeforeMs = 0L;
		LureNoticeShown = false;
	}
}
