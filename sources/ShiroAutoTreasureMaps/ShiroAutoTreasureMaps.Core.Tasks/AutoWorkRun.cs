using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Player;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Work;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using ECommons.DalamudServices;
using ECommons.GameFunctions;

namespace ShiroAutoTreasureMaps.Core.Tasks;

/// <summary>
/// 打工模式：监听小队分享的挖掘点坐标，Level 表容错匹配出世界坐标后，
/// 复用寻宝的前往挖掘点（TravelTo）与 BossMod 战斗逻辑赶往。
/// 寻宝是一种战斗任务：挖出宝箱后整队进入 TreasureHuntDirector 任务（野外守卫+魔纹），
/// 打工角色在任务期间自动战斗并按「打工roll点」应答；任务结束回到等坐标。
/// 只移动+战斗+roll，不挖宝、不进魔纹寻路、不买图；只跟最新一条坐标。
/// </summary>
internal sealed class AutoWorkRun(TreasureSession session, TreasureProgress progress, PartySpotWatcher watcher) : AutoCommon
{
	private const int SpotWaitMs = 1000;

	private const float SpotArriveWithinMeters = 3f;

	private const int PreHuntWaitMs = 300000;

	private const int HuntEndGraceMs = 3000;

	private long huntBeganMs;

	private uint dungeonTerritory;

	private long chamberBeganAt;

	private readonly HashSet<uint> rejectedGateBaseIds = new HashSet<uint>();

	private int gateOpensHandled;

	private long expelHandledAt;

	private int gateCarries;

	private bool exitLeaveTried;

	private bool workMoving;

	private ulong workMoveObjId;

	private Vector3 workMoveDest;

	private long lastWorkMoveAt;

	protected override async Task Execute()
	{
		try
		{
			await WorkSpots();
		}
		catch (Exception exception)
		{
			session.RecordFault(exception, CancelToken);
			throw;
		}
		finally
		{
			ReleaseCombatMovement("work");
		}
	}

	private async Task WorkSpots()
	{
		while (!CancelToken.IsCancellationRequested)
		{
			if (!await EnsureStanding())
			{
				if (!CancelToken.IsCancellationRequested)
				{
					session.Finish(RunEnd.Stopped);
				}
				break;
			}
			if (!watcher.HasPending)
			{
				if (TreasureHuntDirector.IsActive() || DungeonRegistry.IsDungeon(Svc.ClientState.TerritoryType) || Svc.Condition[ConditionFlag.InCombat])
				{
					await WorkSpotHunt();
					continue;
				}
				Status = Loc.T(L.Work.StatusWaitCoord);
				progress.SetPhase(TreasurePhase.Preparing);
				TryAnswerRoll();
				await WaitUntilTimed(() => watcher.HasPending || CancelToken.IsCancellationRequested, SpotWaitMs, "work-wait", 1, logTimeout: false);
				continue;
			}
			if (!watcher.TryTakeLatest(out DigSpotLink link))
			{
				continue;
			}
			Vector3? destination = ResolveLink(link);
			if (!destination.HasValue)
			{
				Diag($"Work: could not match {link.Sender}'s shared spot (territory {link.TerritoryId}, map {link.MapId}) to a Level entry; ignoring.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
				Svc.Chat.Print("[ATM] " + Loc.T(L.Work.ChatNoMatch, link.Sender));
				continue;
			}
			var bagsBefore = BagSnapshot.Capture();
			progress.SetPhase(TreasurePhase.Travelling);
			Status = Loc.T(L.Work.StatusToSpot);
			bool arrived = await TravelTo(link.TerritoryId, destination.GetValueOrDefault(), SpotArriveWithinMeters);
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			if (!arrived)
			{
				Warn($"Work: could not reach {link.Sender}'s spot in {TerritoryNames.Of(link.TerritoryId)}; skipping.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
				continue;
			}
			await SafeDismount("work-spot");
			await WorkSpotHunt();
			LootCleanup.Note(bagsBefore);
			(int gil, var items) = BagSnapshot.Gains(bagsBefore, BagSnapshot.Capture());
			session.RecordWorkSpot(gil, items.IsDefault ? 0 : items.Length);
			bool portal = Messages.ArrivedSince(TreasureLogMessages.PortalAppeared, huntBeganMs)
				|| Messages.ArrivedSince(TreasureLogMessages.PortalPrepared, huntBeganMs);
			if (portal)
			{
				session.NoteWorkPortal();
			}
			DungeonProfile? workProfile = ((dungeonTerritory != 0) ? DungeonRegistry.Find(dungeonTerritory)?.Profile : null);
			int rounds = workProfile?.Rounds ?? 0;
			int floor;
			if (workProfile?.Kind == DungeonKind.Gate)
			{
				int gateFloorParam = Messages.MaxParameterSince(DungeonLogMessages.GateOpened, huntBeganMs, 0);
				floor = Math.Max(1, gateFloorParam + 1);
			}
			else
			{
				floor = Messages.CountSince(DungeonLogMessages.AllEnemiesDefeated, huntBeganMs) + Messages.CountSince(DungeonLogMessages.GymnasionEnemiesDefeated, huntBeganMs) + Messages.CountSince(DungeonLogMessages.BonusRoundStarted, huntBeganMs);
			}
			int seconds = (int)((TreasureMessageWatcher.Now - huntBeganMs) / 1000L);
			Dictionary<uint, int>? rareLoot = null;
			if (!items.IsDefault)
			{
				foreach (ItemGain gain in items)
				{
					if (RareLoot.IsRare(gain.ItemId))
					{
						rareLoot ??= new Dictionary<uint, int>();
						rareLoot[gain.ItemId] = rareLoot.GetValueOrDefault(gain.ItemId) + gain.Quantity;
					}
				}
			}
			Plugin.Instance.WorkLog.Add(link.Sender, TerritoryNames.Of(link.TerritoryId), link.TerritoryId, gil, portal, floor, rounds, seconds, rareLoot);
			NoteMapFinished();
			progress.SetPhase(TreasurePhase.Upkeep);
			await RunUpkeep();
		}
	}

	private Vector3? ResolveLink(in DigSpotLink link)
	{
		if (link.HasWorldPos)
		{
			return WorkSpotResolver.ResolveWorld(link.TerritoryId, link.WorldPos);
		}
		return WorkSpotResolver.Resolve(link.TerritoryId, link.MapId, link.RawX, link.RawY);
	}

	private bool HuntEngaged()
	{
		return TreasureHuntDirector.IsActive()
			|| DungeonRegistry.IsDungeon(Svc.ClientState.TerritoryType)
			|| Svc.Condition[ConditionFlag.InCombat]
			|| DutyWatcher.InContent();
	}

	private async Task WorkSpotHunt()
	{
		huntBeganMs = TreasureMessageWatcher.Now;
		dungeonTerritory = 0u;
		long preHuntDeadline = Environment.TickCount64 + PreHuntWaitMs;
		while (!CancelToken.IsCancellationRequested && !watcher.HasPending)
		{
			if (HuntEngaged())
			{
				break;
			}
			if (Environment.TickCount64 >= preHuntDeadline)
			{
				return;
			}
			EnsureCombatPreset();
			ReleaseCombatMovement("work-spot");
			progress.SetPhase(TreasurePhase.Preparing);
			Status = Loc.T(L.Work.StatusSpotWait);
			TryAnswerRoll();
			await WaitUntilTimed(() => HuntEngaged() || watcher.HasPending || CancelToken.IsCancellationRequested, SpotWaitMs, "work-wait", 1, logTimeout: false);
		}
		if (CancelToken.IsCancellationRequested || watcher.HasPending)
		{
			return;
		}
		progress.SetPhase(TreasurePhase.Fighting);
		await FightWorkField();
		await SettleWorkRolls();
	}

	private string FightStatus()
	{
		if (DungeonRegistry.IsDungeon(Svc.ClientState.TerritoryType))
		{
			return Loc.T(L.Work.StatusDungeonFight);
		}
		return Loc.T(L.Work.StatusHuntFight);
	}

	private const float FieldGuardRangeMeters = 60f;

	private static bool WorkTargetRelevant(IGameObject target, bool inDungeon)
	{
		if (target.IsDead)
		{
			return false;
		}
		if (EnmityList.Contains(target.EntityId))
		{
			return true;
		}
		if (inDungeon)
		{
			return target is IBattleNpc battleNpc && battleNpc.IsHostile();
		}
		return TreasureGuards.IsHuntGuard(target);
	}

	private bool WorkHuntOver(bool inDungeon, int liveGuards)
	{
		if (inDungeon)
		{
			return false;
		}
		if (dungeonTerritory != 0)
		{
			return true;
		}
		if (TreasureHuntDirector.IsActive() || Svc.Condition[ConditionFlag.InCombat] || liveGuards > 0)
		{
			return false;
		}
		return !RecentPortal();
	}

	private bool RecentPortal()
	{
		long since = TreasureMessageWatcher.Now - 60000;
		return Messages.ArrivedSince(TreasureLogMessages.PortalAppeared, since)
			|| Messages.ArrivedSince(TreasureLogMessages.PortalPrepared, since);
	}

	private async Task FightWorkField()
	{
		if (MapGatherTable.IsGathererClassJob(GearsetSwitcher.CurrentClassJobId()))
		{
			Diag("work-spot: on a gatherer class; skipping the fight.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
			return;
		}
		EnsureCombatPreset();
		ReleaseCombatMovement("work-spot");
		long overSince = 0L;
		long vaultQuietAt = 0L;
		long lootActiveAt = 0L;
		long lastLeaveTry = 0L;
		long dungeonSeenAt = 0L;
		uint dungeonEntrySeen = Svc.ClientState.TerritoryType;
		bool lootSeen = false;
		Dictionary<uint, int>? finalClearBags = null;
		int finalGainCount = 0;
		bool finalCofferSeen = false;
		long finalCofferGoneAt = 0L;
		try
		{
			while (!CancelToken.IsCancellationRequested && !watcher.HasPending)
			{
				if (IsKnockedOut())
				{
					break;
				}
				long now = Environment.TickCount64;
				uint territory = Svc.ClientState.TerritoryType;
				bool inDungeon = DungeonRegistry.IsDungeon(territory);
				if (inDungeon)
				{
					dungeonTerritory = territory;
					if (territory != dungeonEntrySeen)
					{
						dungeonEntrySeen = territory;
						session.NoteWorkDungeon();
					}
				}
				else
				{
					dungeonEntrySeen = 0u;
				}
				bool inCombat = Svc.Condition[ConditionFlag.InCombat];
				IBattleNpc? engage = null;
				int live = 0;
				bool finalFloor = false;
				if (inDungeon)
				{
					if (session.WorkAnchorAtMs == 0L)
					{
						session.WorkAnchorAtMs = now;
					}
					dungeonSeenAt = session.WorkAnchorAtMs;
					DungeonProfile? profile = DungeonRegistry.Find(territory)?.Profile;
					if (profile != null)
					{
						engage = DungeonField.NearestEnemy(profile, Plugin.Instance.Configuration.DungeonMandragorasInOrder, out live);
						finalFloor = FinalFloorReached(profile, dungeonSeenAt);
						if (profile.Kind == DungeonKind.Gate)
						{
							if (chamberBeganAt == 0L)
							{
								if (Messages.TryGetLatest(DungeonLogMessages.Expelled, dungeonSeenAt, out TreasureMessage expel))
								{
									expelHandledAt = Math.Max(expelHandledAt, expel.AtMs);
								}
								chamberBeganAt = Math.Max(dungeonSeenAt, expelHandledAt);
							}
							await TrackGateChamber(profile, inCombat || live > 0, now);
						}
						else
						{
							StopWorkMove();
						}
						if (profile.Key == "vault-oneiron" && Plugin.Instance.Configuration.VaultFeverSacks && engage == null && (VaultFever.FeverActive(dungeonSeenAt) || DungeonField.NextSack(profile, null, false) != null))
						{
							vaultQuietAt = 0L;
							lootSeen = false;
							lootActiveAt = 0L;
							await CollectFeverSacksWork(profile, dungeonSeenAt);
							continue;
						}
					}
				}
				else
				{
					dungeonSeenAt = 0L;
					session.WorkAnchorAtMs = 0L;
					chamberBeganAt = 0L;
					gateCarries = 0;
					gateOpensHandled = 0;
					rejectedGateBaseIds.Clear();
					StopWorkMove();
					engage = TreasureGuards.NearestHuntGuard(Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero, FieldGuardRangeMeters, out live);
				}
				if (inDungeon && finalFloor && !inCombat && live == 0)
				{
					if (vaultQuietAt == 0L)
					{
						vaultQuietAt = now;
						lootSeen = false;
						lootActiveAt = 0L;
						finalClearBags = BagSnapshot.Capture();
						finalGainCount = 0;
						finalCofferSeen = false;
						finalCofferGoneAt = 0L;
					}
					DungeonProfile? quietProfile = DungeonRegistry.Find(territory)?.Profile;
					if (quietProfile != null && DungeonField.NearestWorkCoffer(quietProfile, 120f) != null)
					{
						finalCofferSeen = true;
						finalCofferGoneAt = 0L;
					}
					else if (finalCofferSeen && finalCofferGoneAt == 0L)
					{
						finalCofferGoneAt = now;
						Diag("work-dungeon: the final coffer faded; the leader must have opened it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
					}
					if (LootRolls.Pending(static _ => true) > 0 || Messages.ArrivedSince(TreasureLogMessages.ItemObtained, vaultQuietAt))
					{
						lootSeen = true;
						lootActiveAt = now;
					}
					else if (finalClearBags != null)
					{
						(_, var gains) = BagSnapshot.Gains(finalClearBags, BagSnapshot.Capture());
						if (!gains.IsDefault && gains.Length > finalGainCount)
						{
							finalGainCount = gains.Length;
							lootSeen = true;
							lootActiveAt = now;
						}
					}
					bool lootSettled = LootRolls.Pending(static _ => true) == 0;
					bool cofferOpen = finalCofferGoneAt != 0L || (!finalCofferSeen && now - vaultQuietAt >= 20000L);
					bool leaveNow = lootSettled && ((cofferOpen && lootSeen && now - lootActiveAt >= 8000L) || now - vaultQuietAt >= 120000L || (cofferOpen && !lootSeen && now - vaultQuietAt >= 30000L));
					if (leaveNow)
					{
						progress.SetPhase(TreasurePhase.Finishing);
						Status = Loc.T(L.Work.StatusVaultDone);
						StopWorkMove();
						if (!exitLeaveTried)
						{
							exitLeaveTried = true;
							await WorkLeaveThroughExit(quietProfile);
						}
						else if (now - lastLeaveTry >= 1000L)
						{
							lastLeaveTry = now;
							LeaveContent();
						}
					}
				}
				else if (!inDungeon)
				{
					vaultQuietAt = 0L;
					lootSeen = false;
					lastLeaveTry = 0L;
					exitLeaveTried = false;
				}
				if (WorkHuntOver(inDungeon, live))
				{
					if (overSince == 0L)
					{
						overSince = now;
					}
					else if (now - overSince >= HuntEndGraceMs)
					{
						break;
					}
				}
				else
				{
					overSince = 0L;
				}
				await KeepPresetFighting("work-spot");
				IGameObject? target = Svc.Targets.Target;
				if (target != null && (target.IsDead || !WorkTargetRelevant(target, inDungeon)))
				{
					Svc.Targets.Target = null;
				}
				if (!inCombat && Svc.Targets.Target == null && engage != null)
				{
					Svc.Targets.Target = engage;
				}
				string status = FightStatus();
				if (Status != status)
				{
					Status = status;
				}
				TryAnswerRoll();
				await NextFrame(15);
			}
		}
		finally
		{
			StopWorkMove();
			BossModIPC.Instance.ClearActive();
			HoldCombatMovement("work-spot");
		}
	}

	private async Task CollectFeverSacksWork(DungeonProfile profile, long dungeonSeenAt)
	{
		Status = Loc.T(L.Work.StatusFeverSacks);
		HoldCombatMovement("work-fever");
		Dictionary<ulong, Vector3> skipped = new Dictionary<ulong, Vector3>();
		Dictionary<ulong, int> failedWalks = new Dictionary<ulong, int>();
		long lastSackAt = 0L;
		long deadline = Environment.TickCount64 + 110000;
		try
		{
			await WaitForNavmeshReady(8000);
			while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
			{
				if (IsKnockedOut() || !DungeonRegistry.IsDungeon(Svc.ClientState.TerritoryType))
				{
					break;
				}
				long now = Environment.TickCount64;
				if (DungeonField.NearestEnemy(profile, Plugin.Instance.Configuration.DungeonMandragorasInOrder, out _) != null)
				{
					break;
				}
				Vector3? dodge = VaultFever.DodgePoint();
				if (dodge != null)
				{
					await WorkWalkTo(dodge.Value, 1f, 6000, "work-fever-dodge", static () => !VaultFever.PlayerThreatened());
					continue;
				}
				IGameObject? sack = DungeonField.NextSack(profile, skipped, false, VaultFever.PositionInDanger);
				if (sack == null)
				{
					if (!VaultFever.FeverActive(dungeonSeenAt) && (lastSackAt == 0L || now - lastSackAt > 5000L))
					{
						break;
					}
					await NextFrame(5);
					continue;
				}
				ulong sackId = sack.GameObjectId;
				Vector3 position = sack.Position;
				if (failedWalks.TryGetValue(sackId, out var fails) && fails >= 2)
				{
					skipped[sackId] = position;
					continue;
				}
				lastSackAt = now;
				int polls = 0;
				Func<bool> abortEarly = () =>
				{
					if (VaultFever.PlayerThreatened() || VaultFever.PositionInDanger(position))
					{
						return true;
					}
					IGameObject? current = Svc.Objects.SearchById(sackId);
					if (current == null || DungeonField.SackMoved(current, position))
					{
						return true;
					}
					if ((++polls & 7) == 0)
					{
						IGameObject? better = DungeonField.NextSack(profile, skipped, false, VaultFever.PositionInDanger);
						if (better != null && better.GameObjectId != sackId && SackScore(profile, better) * 1.4f < SackScore(profile, current))
						{
							return true;
						}
					}
					return false;
				};
				int walkResult = await WorkWalkTo(position, 0.4f, 9000, "work-fever", abortEarly);
				if (VaultFever.PlayerThreatened())
				{
					continue;
				}
				bool arrived = WithinReach(position, 1.2f);
				IGameObject? current = Svc.Objects.SearchById(sackId);
				bool taken = current == null || DungeonField.SackMoved(current, position);
				if (!taken && arrived)
				{
					await WaitUntilTimed(() =>
					{
						IGameObject? check = Svc.Objects.SearchById(sackId);
						return check == null || DungeonField.SackMoved(check, position) || VaultFever.PlayerThreatened();
					}, 300, "work sack", 3, logTimeout: false);
					if (VaultFever.PlayerThreatened())
					{
						continue;
					}
					current = Svc.Objects.SearchById(sackId);
					taken = current == null || DungeonField.SackMoved(current, position);
					if (!taken)
					{
						skipped[sackId] = position;
					}
				}
				else if (!taken && walkResult < 0)
				{
					failedWalks[sackId] = fails + 1;
					if (fails + 1 >= 2)
					{
						skipped[sackId] = position;
					}
				}
				TryAnswerRoll();
				await NextFrame(5);
			}
		}
		finally
		{
			StopWorkMove();
			ReleaseCombatMovement("work-fever");
		}
	}

	private static float SackScore(DungeonProfile profile, IGameObject sack)
	{
		float weight = (profile.IsGoldSack(sack.BaseId) ? 1f : 9f);
		return Vector3.DistanceSquared(DungeonField.PlayerPosition, sack.Position) * weight;
	}

	private async Task<int> WorkWalkTo(Vector3 dest, float arrive, int timeoutMs, string scope, Func<bool>? abortEarly = null)
	{
		NavmeshIPC nav = NavmeshIPC.Instance;
		if (!nav.PathfindAndMoveCloseTo(dest, fly: false, arrive))
		{
			return -1;
		}
		long deadline = Environment.TickCount64 + timeoutMs;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
		{
			if (abortEarly != null && abortEarly())
			{
				nav.Stop();
				return 0;
			}
			Vector3 position = Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;
			if (Vector3.Distance(position, dest) <= arrive)
			{
				return 1;
			}
			if (!nav.IsBusy())
			{
				position = Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;
				return (Vector3.Distance(position, dest) <= arrive * 2f) ? 1 : (-1);
			}
			await NextFrame(5);
		}
		nav.Stop();
		return -1;
	}

	private bool FinalFloorReached(DungeonProfile profile, long dungeonSeenAt)
	{
		if (profile.Kind == DungeonKind.Slot)
		{
			return Messages.CountSince(DungeonLogMessages.SlotSpinning, dungeonSeenAt) + Messages.CountSince(DungeonLogMessages.SummonCircleStarted, dungeonSeenAt) >= profile.Rounds;
		}
		long opensSince = Math.Max(dungeonSeenAt, expelHandledAt);
		if (Messages.TryGetLatest(DungeonLogMessages.GateOpened, opensSince, out TreasureMessage opened) && opened.TryGetParameter(0, out var gateFloor) && gateFloor > 0)
		{
			return gateFloor + 1 >= profile.Rounds;
		}
		return gateCarries >= profile.Rounds - 1 || Messages.CountSince(DungeonLogMessages.GateOpened, opensSince) >= profile.Rounds - 1;
	}

	private async Task TrackGateChamber(DungeonProfile profile, bool busy, long now)
	{
		if (chamberBeganAt == 0L)
		{
			chamberBeganAt = now;
		}
		if (Messages.TryGetLatest(DungeonLogMessages.Expelled, chamberBeganAt, out TreasureMessage expel) && expel.AtMs > expelHandledAt)
		{
			expelHandledAt = expel.AtMs;
			gateCarries = 0;
			chamberBeganAt = now;
			gateOpensHandled = 0;
			rejectedGateBaseIds.Clear();
			StopWorkMove();
			Diag("work-dungeon: a trap expelled the party; the gate run starts over.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
			return;
		}
		if (busy)
		{
			StopWorkMove();
			return;
		}
		if (GateOpenedThisChamber())
		{
			int opens = Messages.CountSince(DungeonLogMessages.GateOpened, chamberBeganAt);
			if (opens > gateOpensHandled)
			{
				gateOpensHandled = opens;
				rejectedGateBaseIds.Clear();
			}
			await WalkThroughGateWork(profile);
			return;
		}
		IGameObject? coffer = DungeonField.NearestWorkCoffer(profile, 120f);
		if (coffer != null)
		{
			EnsureWorkMove(coffer.Position, 3f, coffer.GameObjectId, now);
			return;
		}
		StopWorkMove();
	}

	private bool GateOpenedThisChamber()
	{
		return chamberBeganAt != 0L && Messages.CountSince(DungeonLogMessages.GateOpened, chamberBeganAt) > 0;
	}

	private async Task WalkThroughGateWork(DungeonProfile profile)
	{
		NavmeshIPC nav = NavmeshIPC.Instance;
		IGameObject? best = null;
		Vector3 bestCircle = default;
		float bestScore = float.MaxValue;
		foreach (IGameObject gate in DungeonField.WorkAdvanceObjects(profile))
		{
			if (rejectedGateBaseIds.Contains(gate.BaseId))
			{
				continue;
			}
			Vector3? circle = profile.CircleBehind(gate.BaseId);
			if (!circle.HasValue)
			{
				continue;
			}
			float score = NearestMemberDistance(gate.Position);
			if (score < bestScore)
			{
				bestScore = score;
				best = gate;
				bestCircle = circle.GetValueOrDefault();
			}
		}
		if (best == null)
		{
			return;
		}
		Vector3 gatePos = best.Position;
		Vector3 dir = bestCircle - gatePos;
		dir.Y = 0f;
		dir = ((dir.LengthSquared() > 0.01f) ? Vector3.Normalize(dir) : Vector3.UnitZ);
		Vector3 front = gatePos - dir * 2.5f;
		front.Y = bestCircle.Y;
		Diag($"work-dungeon: gate {best.BaseId} opened; walking to its front, then straight through.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
		int approached = await WorkWalkTo(front, 2f, 12000, "work-gate-front");
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		if (approached < 0)
		{
			rejectedGateBaseIds.Add(best.BaseId);
			Diag($"work-dungeon: could not get in front of gate {best.BaseId}; trying another.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
			StopWorkMove();
			return;
		}
		Vector3 p1 = gatePos + dir * 3f;
		Vector3 p2 = gatePos + dir * 8f;
		Vector3 p3 = gatePos + dir * 14f;
		p1.Y = bestCircle.Y;
		p2.Y = bestCircle.Y;
		p3.Y = bestCircle.Y;
		nav.MoveAlong(new List<Vector3> { p1, p2, p3 }, fly: false);
		workMoving = true;
		workMoveObjId = best.GameObjectId;
		workMoveDest = p3;
		lastWorkMoveAt = Environment.TickCount64;
		Vector3 walkStart = Svc.Objects.LocalPlayer?.Position ?? gatePos;
		bool carried = false;
		long deadline = Environment.TickCount64 + 10000;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
		{
			if (ZoningNow())
			{
				carried = true;
				break;
			}
			Vector3 current = Svc.Objects.LocalPlayer?.Position ?? walkStart;
			if (Vector3.Distance(current, walkStart) > 25f || Vector3.Distance(current, bestCircle) > 30f)
			{
				carried = true;
				break;
			}
			await NextFrame(5);
		}
		StopWorkMove();
		if (!carried)
		{
			rejectedGateBaseIds.Add(best.BaseId);
			Diag($"work-dungeon: gate {best.BaseId}'s passage did not carry the character; trying another.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
			return;
		}
		long landDeadline = Environment.TickCount64 + 10000;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < landDeadline)
		{
			if (!ZoningNow() && Svc.Objects.LocalPlayer != null)
			{
				break;
			}
			await NextFrame(5);
		}
		StopWorkMove();
		await NextFrame(20);
		gateCarries++;
		chamberBeganAt = Environment.TickCount64;
		gateOpensHandled = 0;
		rejectedGateBaseIds.Clear();
		Diag($"work-dungeon: carried into the next chamber ({gateCarries} so far).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
	}

	private async Task WorkLeaveThroughExit(DungeonProfile? profile)
	{
		IGameObject? exit = ((profile != null) ? DungeonField.NearestExit(profile) : null);
		if (exit != null)
		{
			ulong exitId = exit.GameObjectId;
			Diag($"work-dungeon: the field is quiet; leaving through the exit {exit.BaseId}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
			bool promptBefore = NpcInteraction.SelectYesnoOpen();
			bool interacted = false;
			IGameObject? target = await ApproachObject(() => Svc.Objects.SearchById(exitId), $"exit {exitId:X}", "work-exit");
			if (target != null && await ReadyToInteract("work-exit"))
			{
				interacted = await InteractWithObject(target, () => NpcInteraction.SelectYesnoOpen() || ZoningNow(), "work-exit");
			}
			if (NpcInteraction.SelectYesnoOpen())
			{
				string text = NpcInteraction.SelectYesnoText();
				if (!interacted | promptBefore)
				{
					Warn("work-exit: '" + text + "' did not come from the run's interaction; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
				}
				else if (Game.ForeignPrompts.Matches(text))
				{
					Warn("work-exit: '" + text + "' is another player's invitation; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
				}
				else
				{
					Diag("work-exit: the game asks '" + text + "'; answering Yes.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
					DialogDriver.Confirm();
				}
			}
			long deadline = Environment.TickCount64 + 15000;
			while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
			{
				if (ZoningNow())
				{
					return;
				}
				await NextFrame(5);
			}
			Diag("work-dungeon: the exit did not take the character out; leaving the duty directly.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoWorkRun.cs");
		}
		LeaveContent();
	}

	private static bool ZoningNow()
	{
		if (!Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return Svc.Condition[ConditionFlag.BetweenAreas51];
		}
		return true;
	}

	private static float NearestMemberDistance(Vector3 point)
	{
		IPlayerCharacter? local = Svc.Objects.LocalPlayer;
		if (local == null)
		{
			return float.MaxValue;
		}
		float best = float.MaxValue;
		bool any = false;
		var objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			if (objects[i] is IPlayerCharacter member && member.EntityId != local.EntityId && !member.IsDead)
			{
				any = true;
				float dist = Vector3.Distance(point, member.Position);
				if (dist < best)
				{
					best = dist;
				}
			}
		}
		return any ? best : Vector3.Distance(point, local.Position);
	}

	private void EnsureWorkMove(Vector3 dest, float arrive, ulong objId, long now)
	{
		NavmeshIPC nav = NavmeshIPC.Instance;
		Vector3 pos = Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;
		bool sameDest = workMoving && workMoveObjId == objId && Vector3.DistanceSquared(dest, workMoveDest) <= 4f;
		bool due = sameDest ? now - lastWorkMoveAt >= 2000L : now - lastWorkMoveAt >= 800L;
		if (!due)
		{
			return;
		}
		if (sameDest && nav.IsBusy())
		{
			return;
		}
		if (Vector3.Distance(pos, dest) <= arrive)
		{
			workMoving = false;
			return;
		}
		lastWorkMoveAt = now;
		if (nav.PathfindAndMoveCloseTo(dest, fly: false, arrive))
		{
			workMoving = true;
			workMoveObjId = objId;
			workMoveDest = dest;
		}
	}

	private void StopWorkMove()
	{
		if (workMoving)
		{
			workMoving = false;
			workMoveObjId = 0UL;
			if (Svc.Objects.LocalPlayer != null)
			{
				NavmeshIPC.Instance.Stop();
			}
		}
	}

	private long nextRollAt;

	private void TryAnswerRoll()
	{
		long now = Environment.TickCount64;
		if (now < nextRollAt)
		{
			return;
		}
		LootRoll choice = Plugin.Instance.Configuration.WorkLootRoll;
		if (choice == LootRoll.Manual || !LootRolls.Available)
		{
			return;
		}
		if (LootRolls.Pending(static _ => true) > 0)
		{
			nextRollAt = now + 1000;
			LootRolls.Roll(choice, static _ => true);
		}
	}

	private async Task SettleWorkRolls()
	{
		LootRoll choice = Plugin.Instance.Configuration.WorkLootRoll;
		if (choice == LootRoll.Manual || !LootRolls.Available)
		{
			return;
		}
		long deadline = Environment.TickCount64 + 30000;
		long nextRollAt = 0L;
		long quietSince = Environment.TickCount64;
		while (!CancelToken.IsCancellationRequested)
		{
			long now = Environment.TickCount64;
			if (now >= deadline || now - quietSince > 6000)
			{
				break;
			}
			if (LootRolls.Pending(static _ => true) > 0)
			{
				quietSince = now;
				if (now >= nextRollAt)
				{
					nextRollAt = now + 1000;
					LootRolls.Roll(choice, static _ => true);
				}
			}
			await NextFrame(30);
		}
	}
}
