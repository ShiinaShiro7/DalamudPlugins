using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public sealed class TreasureSession
{
	private readonly HashSet<byte> marketSkippedRanks = new HashSet<byte>();

	private long pausedMs;

	private long pauseStartedAtMs;

	private DateTime? endedAt;

	private uint portalMapItemId;

	private MapLogEntry? portalLogEntry;

	private int ownDungeonEntry;

	private int mapsCarriedThrough;

	private int stopAfterMapMark;

	internal bool Recorded;

	internal bool AfterActionDispatched;

	internal MapInProgress? ActiveMap;

	internal DungeonInProgress? ActiveDungeon;

	internal uint StartWorldId { get; }

	internal PortalLead? PendingPortal { get; set; }

	internal bool InOwnDungeon
	{
		get
		{
			if (ownDungeonEntry != 0)
			{
				return ownDungeonEntry == DutyWatcher.ZoneEntry;
			}
			return false;
		}
	}

	public DateTime StartedAt { get; } = DateTime.UtcNow;

	public string JobAbbreviation { get; private set; }

	public int MapsCompleted { get; private set; }

	public int MapsRun { get; private set; }

	public int MapsTimedOut { get; private set; }

	public int MapsKnockedOut { get; private set; }

	public int MapsDigFailed { get; private set; }

	public int MapsUnreachable { get; private set; }

	public int MapsFaulted { get; private set; }

	public int PortalsSeen { get; private set; }

	public int DungeonsRun { get; private set; }

	public int DungeonsCleared { get; private set; }

	public int Gil { get; private set; }

	public int ItemsGained { get; private set; }

	public int Tomestones { get; private set; }

	public int MapsBought { get; private set; }

	public int GilSpentOnMaps { get; private set; }

	public int MapsGathered { get; private set; }

	public int FailedInARow { get; private set; }

	public bool EndedWithFault { get; private set; }

	public bool CompletedByStopCondition { get; private set; }

	internal bool ManyMaps { get; init; }

	internal bool StopAfterMap { get; private set; }

	internal bool StopAfterMapDue
	{
		get
		{
			if (StopAfterMap)
			{
				return mapsCarriedThrough > stopAfterMapMark;
			}
			return false;
		}
	}

	internal Dictionary<uint, int> NotableItems { get; } = new Dictionary<uint, int>();

	internal Dictionary<uint, MapTally> Tallies { get; } = new Dictionary<uint, MapTally>();

	internal int TallyRevision { get; private set; }

	internal RunEnd? EndedBy { get; private set; }

	internal MapRefusal EndRefusal { get; private set; }

	internal bool MarketStopped { get; private set; }

	internal bool DailyGatherTried { get; private set; }

	internal bool SaddlebagGaveUp { get; private set; }

	internal bool MysteriousMapGaveUp { get; private set; }

	internal bool SpareChecked { get; private set; }

	public bool DidNothing
	{
		get
		{
			if (MapsRun == 0 && MapsBought == 0 && MapsGathered == 0)
			{
				return DungeonsRun == 0;
			}
			return false;
		}
	}

	public int MapsFailed => MapsTimedOut + MapsKnockedOut + MapsDigFailed + MapsUnreachable;

	public TimeSpan Elapsed => (endedAt ?? DateTime.UtcNow) - StartedAt - TimeSpan.FromMilliseconds(PausedTotalMs);

	private long PausedTotalMs => pausedMs + ((pauseStartedAtMs == 0L) ? 0 : (Environment.TickCount64 - pauseStartedAtMs));

	public TreasureSession()
	{
		JobAbbreviation = CurrentJobAbbreviation();
		StartWorldId = Worlds.Current;
	}

	internal void MarkOwnDungeon()
	{
		ownDungeonEntry = DutyWatcher.ZoneEntry;
	}

	internal void ClearOwnDungeon()
	{
		ownDungeonEntry = 0;
	}

	internal void NoteMapCarriedThrough()
	{
		mapsCarriedThrough++;
	}

	internal void ToggleStopAfterMap()
	{
		StopAfterMap = !StopAfterMap;
		stopAfterMapMark = mapsCarriedThrough;
	}

	internal void RecordMap(in MapResult result)
	{
		switch (result.Outcome)
		{
		case MapOutcome.Cancelled:
			return;
		case MapOutcome.Faulted:
			MapsFaulted++;
			FailedInARow++;
			return;
		case MapOutcome.Refused:
			if (result.Refusal != MapRefusal.PortalDug)
			{
				return;
			}
			break;
		}
		MapsRun++;
		Gil += result.Gil;
		ItemsGained += result.ItemCount;
		Tomestones += result.Tomestones;
		bool flag = result.PortalSeen || result.Refusal == MapRefusal.PortalDug;
		if (flag)
		{
			PortalsSeen++;
		}
		NoteNotableItems(result.Items);
		CountOutcome(result.Outcome);
		if (result.HasTier)
		{
			uint timewornItemId = result.Tier.TimewornItemId;
			MapTally mapTally = TallyFor(timewornItemId);
			mapTally.Maps++;
			NoteRareItems(mapTally, timewornItemId, result.Items);
			portalMapItemId = (flag ? timewornItemId : 0u);
			MapLogEntry mapLogEntry = Plugin.Instance.MapLog.Add(timewornItemId, flag, (result.Outcome == MapOutcome.Died) ? 1 : 0, result.Duration, result.Items);
			portalLogEntry = (flag ? mapLogEntry : null);
		}
	}

	internal void RecordDungeon(in DungeonResult result)
	{
		if (DungeonOutcomes.Final(result.Outcome))
		{
			DungeonsRun++;
			if (result.Outcome == DungeonOutcome.Cleared)
			{
				DungeonsCleared++;
			}
			Gil += result.Gil;
			ItemsGained += result.ItemCount;
			Tomestones += result.Tomestones;
			NoteNotableItems(result.Items);
			uint mapItemId = ((portalMapItemId != 0) ? portalMapItemId : result.Profile.MapItemId);
			portalMapItemId = 0u;
			MapTally mapTally = TallyFor(mapItemId);
			mapTally.NoteFloor(result.Round);
			NoteRareItems(mapTally, mapItemId, result.Items);
			MapLog mapLog = Plugin.Instance.MapLog;
			MapLogEntry entry = portalLogEntry ?? mapLog.Add(mapItemId, portal: true, 0, result.Duration, ImmutableArray<ItemGain>.Empty);
			portalLogEntry = null;
			mapLog.NoteDungeon(entry, result.Round, result.Profile.Rounds, result.Outcome == DungeonOutcome.Died, result.Items);
		}
	}

	internal void RecordWorkSpot(int gil, int items)
	{
		MapsRun++;
		MapsCompleted++;
		Gil += gil;
		ItemsGained += items;
	}

	internal void NoteWorkDungeon()
	{
		DungeonsRun++;
	}

	internal void NoteWorkPortal()
	{
		PortalsSeen++;
	}

	internal long WorkAnchorAtMs { get; set; }

	internal void RecordPurchase(int gil)
	{
		MapsBought++;
		GilSpentOnMaps += gil;
	}

	internal void StopMarket()
	{
		MarketStopped = true;
	}

	internal void SkipMarketTier(byte rank)
	{
		marketSkippedRanks.Add(rank);
	}

	internal bool MarketSkips(byte rank)
	{
		return marketSkippedRanks.Contains(rank);
	}

	internal void Finish(RunEnd end, MapRefusal refusal = MapRefusal.None)
	{
		EndedBy = end;
		EndRefusal = refusal;
		CompletedByStopCondition = RunEnds.MetStopCondition(end);
	}

	internal void NoteMapGathered()
	{
		MapsGathered++;
	}

	internal void NoteDailyGatherTried()
	{
		DailyGatherTried = true;
	}

	internal void NoteSaddlebagGaveUp()
	{
		SaddlebagGaveUp = true;
	}

	internal void NoteMysteriousMapGaveUp()
	{
		MysteriousMapGaveUp = true;
	}

	internal void NoteSpareChecked()
	{
		SpareChecked = true;
	}

	internal void MarkStopped()
	{
		RunEnd? endedBy = EndedBy;
		RunEnd valueOrDefault = endedBy.GetValueOrDefault();
		if (!endedBy.HasValue)
		{
			valueOrDefault = RunEnd.Stopped;
			RunEnd? endedBy2 = valueOrDefault;
			EndedBy = endedBy2;
		}
	}

	public void Sample()
	{
		if (JobAbbreviation.Length == 0)
		{
			JobAbbreviation = CurrentJobAbbreviation();
		}
	}

	public void RecordFault(Exception exception, CancellationToken cancelToken)
	{
		if (!cancelToken.IsCancellationRequested && !(exception is OperationCanceledException))
		{
			EndedWithFault = true;
			RunLog.Record(RunLogLevel.Error, exception, "The treasure task ended with an unexpected error", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\TreasureSession.cs");
		}
	}

	internal void ClearFault()
	{
		EndedWithFault = false;
	}

	public void BeginPause()
	{
		if (pauseStartedAtMs == 0L)
		{
			pauseStartedAtMs = Environment.TickCount64;
		}
	}

	public void EndPause()
	{
		if (pauseStartedAtMs != 0L)
		{
			pausedMs += Environment.TickCount64 - pauseStartedAtMs;
			pauseStartedAtMs = 0L;
		}
	}

	internal void End()
	{
		DateTime? dateTime = endedAt;
		if (!dateTime.HasValue)
		{
			EndPause();
			endedAt = DateTime.UtcNow;
		}
	}

	private void CountOutcome(MapOutcome outcome)
	{
		switch (outcome)
		{
		case MapOutcome.Looted:
			MapsCompleted++;
			FailedInARow = 0;
			break;
		case MapOutcome.TimedOut:
			MapsTimedOut++;
			FailedInARow = 0;
			break;
		case MapOutcome.Died:
			MapsKnockedOut++;
			FailedInARow = 0;
			break;
		case MapOutcome.DigFailed:
			MapsDigFailed++;
			FailedInARow++;
			break;
		case MapOutcome.Unreachable:
			MapsUnreachable++;
			FailedInARow++;
			break;
		}
	}

	private void NoteNotableItems(ImmutableArray<ItemGain> gains)
	{
		if (gains.IsDefaultOrEmpty)
		{
			return;
		}
		ReadOnlySpan<ItemGain> readOnlySpan = gains.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			ItemGain itemGain = readOnlySpan[i];
			if (NotableLoot.IsNotable(itemGain.ItemId))
			{
				NotableItems[itemGain.ItemId] = NotableItems.GetValueOrDefault(itemGain.ItemId) + itemGain.Quantity;
			}
		}
	}

	private MapTally TallyFor(uint mapItemId)
	{
		TallyRevision++;
		if (!Tallies.TryGetValue(mapItemId, out MapTally value))
		{
			value = new MapTally();
			Tallies[mapItemId] = value;
		}
		return value;
	}

	private static void NoteRareItems(MapTally tally, uint mapItemId, ImmutableArray<ItemGain> gains)
	{
		if (gains.IsDefaultOrEmpty)
		{
			return;
		}
		ReadOnlySpan<ItemGain> readOnlySpan = gains.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			ItemGain itemGain = readOnlySpan[i];
			if (RareLoot.Counts(mapItemId, itemGain.ItemId))
			{
				tally.NoteItem(itemGain.ItemId, itemGain.Quantity);
			}
		}
	}

	private static string CurrentJobAbbreviation()
	{
		return Svc.Objects.LocalPlayer?.ClassJob.ValueNullable?.Abbreviation.ExtractText() ?? string.Empty;
	}
}
