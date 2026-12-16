using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Game;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Game.Player;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Gather;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons;
using ECommons.Automation;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;
using clib.Extensions;
using clib.Services;
using clib.TaskSystem;

namespace ShiroAutoTreasureMaps.Core.Tasks;

public abstract class AutoCommon : AutoTask
{
	private enum CofferStep : byte
	{
		Opened,
		NotFound,
		Unreachable,
		PromptMismatch,
		Cancelled
	}

	private enum UnlockStep : byte
	{
		Unlocked,
		Sealed,
		TimedOut,
		KnockedOut,
		Gone,
		Unreachable,
		Cancelled
	}

	private enum DigAnswer : byte
	{
		Found,
		Portal,
		NotHere,
		Refused,
		NoMap,
		NoAnswer,
		Unreachable,
		Cancelled
	}

	private readonly record struct DigResult(DigAnswer Answer, MapRefusal Refusal = MapRefusal.None, bool Fresh = false);

	private enum DungeonStep : byte
	{
		Lure,
		Bonus,
		Fight,
		Loot,
		Coffer,
		Advance,
		Leave,
		Idle
	}

	private static LootRoll CurrentLootRoll()
	{
		Configuration config = Plugin.Instance.Configuration;
		return Plugin.Instance.Controller.WorkModeActive ? config.WorkLootRoll : config.LootRoll;
	}

	internal sealed class DungeonContext(AutoCommon owner, DungeonInProgress dungeon)
	{
		public DungeonInProgress Dungeon => dungeon;

		public DungeonProfile Profile => dungeon.Profile;

		public Configuration Config => Plugin.Instance.Configuration;

		public bool Cancelled => owner.CancelToken.IsCancellationRequested;

		public string Status
		{
			set
			{
				owner.Status = value;
			}
		}

		public bool Zoning
		{
			get
			{
				if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas])
				{
					return ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51];
				}
				return true;
			}
		}

		public bool InDungeon => ECommons.DalamudServices.Svc.ClientState.TerritoryType == dungeon.Profile.TerritoryId;

		public void Diag(string message, [CallerFilePath] string callerFile = "")
		{
			owner.Diag(message, callerFile);
		}

		public void Warn(string message, [CallerFilePath] string callerFile = "")
		{
			owner.Warn(message, callerFile);
		}

		public Task<bool> Delay(HumanAction action, string label)
		{
			return owner.HumanDelay(action, label);
		}

		public Task DelayMs(int milliseconds)
		{
			return owner.DelayMs(milliseconds);
		}

		public Task<bool> WaitUntil(Func<bool> condition, int timeoutMs, string scope)
		{
			return owner.WaitUntilTimed(condition, timeoutMs, scope);
		}

		public bool MessageSince(uint logMessageId, long sinceMs)
		{
			return Messages.ArrivedSince(logMessageId, sinceMs);
		}

		public bool TryGetMessage(ReadOnlySpan<uint> logMessageIds, long sinceMs, out TreasureMessage message)
		{
			return Messages.TryGetLatest(logMessageIds, sinceMs, out message);
		}

		public bool FieldBusy()
		{
			int count;
			if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && !owner.LureOngoing(Dungeon))
			{
				return NearestEnemy(out count) != null;
			}
			return true;
		}

		public IBattleNpc? NearestEnemy(out int count)
		{
			return DungeonField.NearestEnemy(Profile, Config.DungeonMandragorasInOrder, out count);
		}

		public bool PromptOpen()
		{
			return NpcInteraction.SelectYesnoOpen();
		}

		public void ConfirmPrompt(string scope, bool interacted, bool openBefore)
		{
			if (NpcInteraction.SelectYesnoOpen())
			{
				string text = NpcInteraction.SelectYesnoText();
				if (!interacted | openBefore)
				{
					Warn(scope + ": '" + text + "' did not come from the run's interaction; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					return;
				}
				if (ForeignPrompts.Matches(text))
				{
					Warn(scope + ": '" + text + "' is another player's invitation; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					return;
				}
				Diag(scope + ": the game asks '" + text + "'; answering Yes.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				DialogDriver.Confirm();
			}
		}

		public string DescribeEnemyScan()
		{
			return owner.DescribeDungeonEnemyScan(this);
		}

		public string DescribeTransitionState()
		{
			Vector3 position = DungeonField.PlayerPosition;
			return $"zoning {Zoning} (between {ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas]}/{ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51]}), inDungeon {InDungeon}, territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}, duty {ECommons.DalamudServices.Svc.Condition[ConditionFlag.BoundByDuty]}/{ECommons.DalamudServices.Svc.Condition[ConditionFlag.BoundByDuty56]}/{ECommons.DalamudServices.Svc.Condition[ConditionFlag.BoundByDuty95]}, occupied {GenericHelpers.IsOccupied()}, casting {ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting]}, at ({position.X:F1}, {position.Y:F1}, {position.Z:F1})";
		}

		public async Task<bool> Interact(Func<IGameObject?> find, string name, Func<bool> doneWhen, string scope, bool raised = false)
		{
			IGameObject target = await owner.ApproachObject(find, name, scope, raised);
			bool flag = target == null;
			if (!flag)
			{
				flag = !(await owner.ReadyToInteract(scope));
			}
			if (flag)
			{
				return false;
			}
			return await owner.InteractWithObject(target, doneWhen, scope, raised);
		}

		public async Task<bool> WalkTo(Vector3 destination, float tolerance, Func<bool>? stopWhen, int timeoutMs, string scope)
		{
			await owner.WaitForNavmeshReady(timeoutMs);
			MoveOp walk = new MoveOp((MoveOp move) => move.MoveInZone(destination, MovementConfig.Default.WithTolerance(tolerance), stopWhen));
			await owner.RunCancellable(walk, timeoutMs, scope, StuckDetector.MoveStallAbort(scope));
			Exception fault = walk.Fault;
			if (fault != null)
			{
				Diag(scope + ": the walk faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
			return WithinReach(destination, tolerance) || (stopWhen?.Invoke() ?? false);
		}

		public Task OpenCoffer(IGameObject coffer)
		{
			return owner.DungeonOpenCoffer(this, coffer);
		}

		public Task FightField()
		{
			return owner.FightDungeonField(this);
		}

		public Task AnswerLure()
		{
			return owner.AnswerDungeonLure(this);
		}

		public Task SettleLoot()
		{
			return owner.SettleDungeonLoot(this);
		}

		public Task<bool> LeaveDuty()
		{
			return owner.LeaveDungeonDuty(this);
		}
	}

	private enum FightEnd : byte
	{
		Cleared,
		TimedOut,
		Died,
		Cancelled
	}

	private protected enum PortalStep : byte
	{
		Cleared,
		Skipped,
		Stop
	}

	private enum GroundRouteKind : byte
	{
		Unknown,
		Complete,
		Partial
	}

	private enum LegMode : byte
	{
		OnFoot,
		GroundMount,
		Flight,
		Dive
	}

	private readonly record struct GroundRoute(GroundRouteKind Kind, Vector3 End, float LengthMeters, float ShortfallMeters);

	private readonly record struct LegPlan(LegMode Mode, Vector3 Target, float ShortfallMeters, bool Reachable)
	{
		public bool Rides
		{
			get
			{
				LegMode mode = Mode;
				if (mode - 1 <= LegMode.GroundMount)
				{
					return true;
				}
				return false;
			}
		}

		public float ToleranceFor(float wantedMeters)
		{
			if (!(ShortfallMeters <= 0f))
			{
				return MathF.Max(1.5f, wantedMeters - ShortfallMeters);
			}
			return wantedMeters;
		}
	}

	private readonly record struct ConditionTagRule(string Tag, ConditionFlag[] Flags);

	private enum ZoneTravelResult
	{
		Arrived,
		Failed,
		LeftZone
	}

	private enum LegOutcome
	{
		EndedShort,
		Stalled,
		Faulted,
		MountFailed,
		Remount,
		FalseStart
	}

	private enum TeleportPurpose
	{
		Shortcut,
		Recovery,
		OffMesh,
		Water
	}

	protected const int AfterRunReadyWaitMs = 20000;

	private const int PostRunCommandSpacingMs = 500;

	protected const int SubTaskUnwindGraceMs = 5000;

	private const int CancellablePollFrames = 4;

	private const int CofferSpawnWaitMs = 10000;

	private const int CofferOpenAttempts = 3;

	private const int CofferOpenConfirmMs = 6000;

	private const int CofferRetryDelayMs = 1500;

	private const int UnlockAttempts = 4;

	private const int UnlockAnswerTimeoutMs = 5000;

	private const int FadeExpiryGraceMs = 2000;

	private const int MaxFightRounds = 3;

	private const int HuntFightCapMs = 300000;

	private const int LootAppearWaitMs = 5000;

	private const int LootRollResendMs = 3000;

	private const int MaxRollRounds = 2;

	private const int LootSettleQuietMs = 2000;

	private const int LootSettleCapMs = 15000;

	private const int LootPollFrames = 10;

	private const int MaxOtherChests = 16;

	private const string NeedGreedAddon = "NeedGreed";

	private readonly uint[] chestsBeforeUnlock = new uint[16];

	private int chestsBeforeUnlockCount;

	private const int CombatMovementSettleFrames = 2;

	private const int DelayPollFrames = 2;

	private const int WaitPollFrames = 30;

	private const int NavmeshPollFrames = 120;

	private TreasurePhase currentPhase;

	private const int DecipherAttempts = 2;

	private const int DecipherMenuTimeoutMs = 5000;

	private const int DecipherPickTimeoutMs = 2000;

	private const int DecipherPromptTimeoutMs = 5000;

	private const int DecipherResultTimeoutMs = 10000;

	private const int DecipherCloseTimeoutMs = 3000;

	private const int DecipherRetryDelayMs = 1500;

	private const int DecipherPollFrames = 3;

	private const int DigRecastWaitMs = 11000;

	private const int DigAnswerTimeoutMs = 5000;

	private const int DigRetryDelayMs = 1500;

	private const int DigUsableWaitMs = 3000;

	private const int MaxUnansweredDigs = 3;

	private const float DigStepToleranceMeters = 0.3f;

	private const float DigStepLiftMeters = 3f;

	private const float DigStepFloorHalfExtentMeters = 3f;

	private const int DigStepWatchdogMs = 15000;

	private const int PortalKind = 1;

	private readonly ulong[] coffersBeforeDig = new ulong[8];

	private int coffersBeforeDigCount;

	private const int DungeonTickFrames = 10;

	private const int MaxCofferInteractions = 3;

	private const int CofferAnswerMs = 6000;

	private const int DungeonIdleLimitMs = 25000;

	private const int LeaveQuietMs = 5000;

	private const int DungeonFieldQuietMs = 3000;

	private const int DungeonFightCapMs = 600000;

	private const int LureClickAttempts = 3;

	private const int LureCloseWaitMs = 3000;

	private const int LureQuietLimitMs = 360000;

	private const int LureMiddleCard = 5;

	private const int LureGameChallenges = 5;

	private const int LureGuessWaitMs = 60000;

	private const int LureGuessAnswerMs = 10000;

	private const int LureCardReadMs = 3000;

	private const int BonusRoundCapMs = 120000;

	private const float SackReachMeters = 0.6f;

	private const int SackWalkMs = 10000;

	private const int SackPickupMs = 1200;

	private const int LootPendingWaitMs = 60000;

	private const int LootRetryMs = 20000;

	private const int LeaveZoneWaitMs = 15000;

	private const int AdvanceRetryLimit = 3;

	private const int AdvanceRetryDelayMs = 5000;

	private const int NotReadyAdvanceLimit = 12;

	private const float TransitResumeMeters = 30f;

	private bool lureUnattended;

	private bool priorityTargeting;

	private bool autoTargetPaused;

	private const int FightTickFrames = 15;

	private const int AggroClearMs = 45000;

	private const string PresetMovementModule = "BossMod.Autorotation.MiscAI.NormalMovement";

	private const string PresetMovementTrack = "Destination";

	private const string PresetMovementParked = "None";

	private bool combatPresetEnsured;

	private bool combatPresetRefusalLogged;

	private const int GatherReplyWaitMs = 5000;

	private const float GatherAreaArriveMeters = 30f;

	private const float GatherSweepArriveMeters = 15f;

	private const float GatherSweepMergeMeters = 40f;

	private const float GatherNodeArriveMeters = 4f;

	private const float GatherNodeStandOffMeters = 2.5f;

	private const int GatherNodeLookMs = 3000;

	private const int GatherItemsWaitMs = 2000;

	private const int GatherActionStartWaitMs = 2500;

	private const int GatherActionEndWaitMs = 8000;

	private const int GatherResultWaitMs = 10000;

	private const int MaxMapAttempts = 3;

	private const int GatherCloseWaitMs = 3000;

	private const int MaxNodeGathers = 12;

	private const uint MapBagSlots = 1u;

	private const int GatherSettleMs = 300;

	private const int GatherPollFrames = 3;

	private const int LeaveAttackersMs = 60000;

	private const float LeaveArriveMeters = 5f;

	private const int SwitchBackRetryMs = 3000;

	private Vector3? gatherRetreat;

	private const int GuardQuietMs = 3000;

	private const int NoGuardsGraceMs = 20000;

	private const long HuntEndGraceSeconds = 10L;

	private const int GuardFightCapMs = 600000;

	private const int MinTrustedHuntMs = 60000;

	private const float GuardRejoinWithinMeters = 3f;

	private const float EngageAtOnceAtHealth = 0.5f;

	private const int HumanizeTeleportWatchdogMs = 60000;

	private const int HumanizeWalkWatchdogMs = 90000;

	private const int HumanizeNavmeshWaitMs = 60000;

	private const int HumanizePlayerWaitMs = 500;

	private const int HumanizeIdleWithoutRouteMs = 1500;

	private const int HumanizeMinHopBudgetMs = 4000;

	private const int HumanizeCandidateAttempts = 8;

	private const float HumanizeArrivalToleranceMeters = 4f;

	private const float HumanizeCandidateHalfExtentXZ = 10f;

	private const float HumanizeCandidateHalfExtentY = 5f;

	private const float HumanizeMinSnapFraction = 0.5f;

	private const float HumanizeMaxDetourRatio = 2f;

	private const int InteractObjectWaitMs = 10000;

	private const int InteractApproachWatchdogMs = 20000;

	private const float InteractRangeMeters = 3f;

	private const float InteractHeightMeters = 5f;

	private const float InteractApproachToleranceMeters = 0.5f;

	private const float InteractStandSearchMeters = 5f;

	private const int InteractReadyTimeoutMs = 10000;

	private const int InteractTargetSettleMs = 1000;

	private const int InteractResultTimeoutMs = 5000;

	private const int InteractUiCheckFrames = 2;

	private const int MaxLandingSpots = 3;

	private const float LandingRingRadiusMeters = 6f;

	private const int LandingRingPoints = 6;

	private const int LandingCandidateCount = 7;

	private const float LandingFloorHalfExtentMeters = 3f;

	private const float LandingProbeLiftMeters = 30f;

	private const float LandingArriveMeters = 1.5f;

	private const int LandingFlightWatchdogMs = 20000;

	private const int LandingDismountWatchdogMs = 6000;

	private const int GroundDismountWatchdogMs = 8000;

	private const float LandingBackOffMeters = 8f;

	private const int LandingBackOffMs = 1500;

	private protected const float LandsOnTheSpot = 0f;

	private const int GroundSettleTimeoutMs = 5000;

	private const int GroundSettleStableMs = 300;

	private const float GroundSettleStableMeters = 0.05f;

	private const int GroundSettlePollFrames = 2;

	private readonly Vector3[] landingSpots = new Vector3[7];

	private const float CofferSearchMeters = 60f;

	private const float GuardSearchMeters = 50f;

	private const float PortalSearchMeters = 60f;

	private TreasureProgress? mapProgress;

	private bool huntClockLogged;

	private const int MessagePollFrames = 5;

	private const uint PortalPromptAddonRow = 8116u;

	private const int PortalAppearWaitMs = 8000;

	private const int PortalEnterAttempts = 3;

	private const int PortalAnswerMs = 5000;

	private const int PortalZoneWaitMs = 30000;

	private const int DungeonSettleNavmeshMs = 30000;

	private const int HandedBackWaitMs = 1800000;

	private const int HandedBackPollMs = 1000;

	private const int PortalCleanupWaitMs = 30000;

	private const int DungeonCleanupWaitMs = 120000;

	private static string[]? portalPromptFragments;

	private const float RepairMenderReachMeters = 4f;

	private const int RepairInteractWaitMs = 15000;

	private const int RepairWindowWaitMs = 10000;

	private const int RepairConfirmWaitMs = 5000;

	private const int RepairFinishWaitMs = 30000;

	private const int RepairFinishPollFrames = 60;

	private const float RepairSelfSuccessMarginPercent = 5f;

	private const float RepairDoneConditionPercent = 95f;

	private const int ReviveCommand = 200;

	private const int ReviveReturn = 8;

	private const int ReviveAccept = 5;

	private const int RaiseWaitMs = 30000;

	private const int RaisePollMs = 1000;

	private const int ReviveTransitionMs = 60000;

	private const int ReturnReissueMs = 1500;

	private const int RevivePollMs = 250;

	private const int WeaknessSettleMs = 1000;

	private const int RouteQueryTimeoutMs = 5000;

	private const float PartialRouteGapMeters = 0.75f;

	private const float RouteGoalHalfExtentMeters = 5f;

	private const float FlightMinMeters = 80f;

	private const float MinLegToleranceMeters = 1.5f;

	private static readonly MovementConfig flightMovement = MovementConfig.Default.WithOptions(MovementOptions.Mount | MovementOptions.Fly);

	private static readonly MovementConfig groundMountMovement = MovementConfig.Default.WithOptions(MovementOptions.Mount);

	private static readonly MovementConfig walkMovement = MovementConfig.Default;

	private const float SpotHeightSearchHalfExtentMeters = 5f;

	private const float SpotHeightFallbackHalfExtentMeters = 10f;

	private const float SpotHeightFallbackVerticalMeters = 300f;

	private const float SpotHeightHintLiftMeters = 10f;

	private const int TeleportCastClearMs = 10000;

	private const int GroundingMoveMs = 20000;

	private const int ZoneLoadSettleMs = 5000;

	private const int TeleportRetryBackoffMs = 2000;

	private const int ReturnHomeWaitMs = 30000;

	private const int ReturnHomeReissueMs = 3000;

	private const int ReturnHomePollMs = 250;

	private const uint ReturnGeneralActionId = 8u;

	private const int MaxTeleportFaults = 2;

	private const int StallsBeforeReturnHome = 2;

	private const int GatewayAttempts = 3;

	private const int AethernetLegMs = 90000;

	private const int AethernetNavmeshWaitMs = 60000;

	private const int AethernetNavmeshPollFrames = 60;

	private const float GroundSearchHalfExtentMeters = 30f;

	private const float GroundedEnoughMeters = 2f;

	private const float GroundArrivalToleranceMeters = 3f;

	private static readonly ConditionTagRule[] conditionTagRules = new ConditionTagRule[10]
	{
		new ConditionTagRule("combat", new ConditionFlag[1] { ConditionFlag.InCombat }),
		new ConditionTagRule("cast", new ConditionFlag[2]
		{
			ConditionFlag.Casting,
			ConditionFlag.Casting87
		}),
		new ConditionTagRule("mount", new ConditionFlag[2]
		{
			ConditionFlag.Mounted,
			ConditionFlag.RidingPillion
		}),
		new ConditionTagRule("flight", new ConditionFlag[1] { ConditionFlag.InFlight }),
		new ConditionTagRule("dive", new ConditionFlag[1] { ConditionFlag.Diving }),
		new ConditionTagRule("swim", new ConditionFlag[1] { ConditionFlag.Swimming }),
		new ConditionTagRule("jump", new ConditionFlag[2]
		{
			ConditionFlag.Jumping,
			ConditionFlag.Jumping61
		}),
		new ConditionTagRule("moved", new ConditionFlag[1] { ConditionFlag.BeingMoved }),
		new ConditionTagRule("zoning", new ConditionFlag[2]
		{
			ConditionFlag.BetweenAreas,
			ConditionFlag.BetweenAreas51
		}),
		new ConditionTagRule("occupied", new ConditionFlag[3]
		{
			ConditionFlag.Occupied33,
			ConditionFlag.Occupied38,
			ConditionFlag.Occupied39
		})
	};

	private const string ReturnPromptAddonName = "SelectYesno";

	private static readonly uint[] ReturnPromptAddonRows = new uint[2] { 196u, 117u };

	private const int TravelTeleportWatchdogMs = 60000;

	private const int TravelNavmeshWaitMs = 60000;

	private const int TravelNavmeshPollFrames = 60;

	private const int TravelPlayerReadyWaitMs = 30000;

	private const int TravelBaseBudgetMs = 60000;

	private const int TravelMaxBudgetMs = 900000;

	private const float TravelMinSpeedMetersPerSecond = 3f;

	private const int TravelProgressLogMs = 15000;

	private const int MaxZoneEntries = 2;

	private const int MaxTravelStalls = 5;

	private const int StallsBeforeUnstick = 2;

	private const int StallsBeforeTeleportRecovery = 3;

	private const int MaxFalseStarts = 3;

	private const int MaxLandmassTeleports = 2;

	private const int FalseStartSettleMs = 1500;

	private const int StillnessConfirmMs = 300;

	private const int StillnessPollMs = 100;

	private const float StillnessMeters = 0.2f;

	private const float TeleportShortcutMinSavingMeters = 300f;

	private const float TeleportRecoveryMinHopMeters = 50f;

	private const float TeleportMovedMeters = 3f;

	private const float MountMinMeters = 30f;

	private const float SnapLiftMeters = 3f;

	private const float SnapHalfExtentMeters = 5f;

	private const float SnapMaxDropMeters = 10f;

	private const float SnapReportMeters = 1f;

	private const uint JumpGeneralActionId = 2u;

	private const int UnstickSettleMs = 1000;

	private const float UnstickStepHalfExtentMeters = 6f;

	private const float UnstickStepMinMeters = 1.5f;

	private const float UnstickStepToleranceMeters = 0.5f;

	private const int UnstickStepWatchdogMs = 8000;

	private const float UnstickSideStepMeters = 4f;

	private const float UnstickSideStepHalfExtentMeters = 3f;

	private const float AetheryteFloorHalfExtentMeters = 10f;

	private const float SurfaceSearchHalfExtentMeters = 5f;

	private const float SurfaceArriveMeters = 3f;

	private const int SurfaceWatchdogMs = 60000;

	private bool outsideMovementWarned;

	private Vector3? teleportLanding;

	private uint teleportLandingTerritoryId;

	private bool teleportLandingTrustLogged;

	private const int UpkeepConsumeWaitMs = 6000;

	private const int UpkeepConsumeCheckFrames = 100;

	private const int UpkeepRepairRetryMs = 600000;

	private const int UpkeepBreakRetryMs = 300000;

	private const int UpkeepCleanupWaitMs = 120000;

	private int mapsSinceBreak;

	private long repairRetryAtMs;

	private long breakRetryAtMs;

	private const float WalkArrivalSlackMeters = 2f;

	private const float FlightHoverSlackMeters = 6f;

	private const int DismountWatchdogMs = 30000;

	private const int WorldChangeTimeoutMs = 180000;

	private const int WorldChangeNavmeshWaitMs = 30000;

	private static ReadOnlySpan<uint> CofferOpenedMessages => new uint[5] { 3756u, 9361u, 9363u, 3766u, 4405u };

	private static ReadOnlySpan<uint> UnlockReplies => new uint[4] { 3755u, 3754u, 3773u, 3752u };

	internal TreasurePhase CurrentPhase
	{
		get
		{
			return currentPhase;
		}
		private set
		{
			if (currentPhase != value)
			{
				currentPhase = value;
				OnPhaseChanged(value);
			}
		}
	}

	private static ReadOnlySpan<uint> DigReplies => new uint[8] { 3759u, 3761u, 3751u, 3762u, 3763u, 3764u, 3760u, 579u };

	private protected Exception? DungeonFault { get; private set; }

	private static ReadOnlySpan<uint> LureMessages => new uint[8] { 6967u, 6966u, 6969u, 6965u, 6968u, 6970u, 6971u, 6972u };

	private protected Exception? MapFault { get; private set; }

	private protected static TreasureMessageWatcher Messages => Plugin.Instance.Messages;

	private static string[] PortalPromptFragments
	{
		get
		{
			string[]? array = portalPromptFragments;
			if (array == null)
			{
				Addon? rowOrDefault = ECommons.DalamudServices.Svc.Data.GetExcelSheet<Addon>().GetRowOrDefault(8116u);
				array = (portalPromptFragments = ((!rowOrDefault.HasValue) ? Array.Empty<string>() : GameText.FixedFragments(rowOrDefault.GetValueOrDefault().Text)));
			}
			return array;
		}
	}

	private protected async Task<bool> WaitUntilSafeToFinish(string scope)
	{
		await FightOffAttackers(scope);
		return await WaitUntilTimed(IsSafeToFinish, 20000, scope + "-ready");
	}

	protected async Task SendPostRunCommands(string commandBlock)
	{
		if (string.IsNullOrWhiteSpace(commandBlock))
		{
			return;
		}
		Status = "Sending your chat commands";
		string[] lines = commandBlock.Split('\n');
		for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			string text = lines[lineIndex].Trim();
			if (text.Length != 0)
			{
				if (!text.StartsWith('/'))
				{
					Warn("Post-run line skipped, commands must start with '/': " + text, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.AfterRun.cs");
					continue;
				}
				SendPostRunCommand(text);
				await DelayMs(500);
			}
		}
	}

	private void SendPostRunCommand(string command)
	{
		try
		{
			Diag("Post-run command: " + command, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.AfterRun.cs");
			Chat.ExecuteCommand(command);
		}
		catch (Exception ex)
		{
			RunLog.Error("Post-run command '" + command + "' failed: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.AfterRun.cs");
		}
	}

	private static bool IsSafeToFinish()
	{
		if (ECommons.DalamudServices.Svc.Objects.LocalPlayer != null && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting];
		}
		return false;
	}

	internal async Task<bool> RunCancellable(AutoTask operation, int timeoutMs, string label, Func<bool>? abortIf = null)
	{
		TaskCompletionSource completion = new TaskCompletionSource();
		operation.Run(() =>
		{
			completion.TrySetResult();
		});
		Task work = completion.Task;
		using (CancelToken.Register(() =>
		{
			TryCancel(operation, label);
		}))
		{
			long deadline = Environment.TickCount64 + timeoutMs;
			bool aborted = false;
			bool abortThrew = false;
			while (!work.IsCompleted && Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
			{
				if (abortIf != null && ShouldAbort(abortIf, label, ref abortThrew))
				{
					aborted = true;
					break;
				}
				await NextFrame(4);
			}
			if (work.IsCompleted)
			{
				return true;
			}
			if (CancelToken.IsCancellationRequested)
			{
				TryCancel(operation, label);
				return false;
			}
			Diag(aborted ? ("RunCancellable '" + label + "' aborting sub-task (abort condition met)") : $"WATCHDOG: '{label}' exceeded {timeoutMs / 1000}s; cancelling sub-task", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Cancellable.cs");
			TryCancel(operation, label);
			long grace = Environment.TickCount64 + 5000;
			while (!work.IsCompleted && Environment.TickCount64 < grace)
			{
				await NextFrame(4);
			}
			if (!work.IsCompleted)
			{
				Diag($"WATCHDOG: '{label}' did not unwind {5}s after Cancel (unexpected)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Cancellable.cs");
			}
			return false;
		}
	}

	private bool ShouldAbort(Func<bool> abortIf, string label, ref bool abortThrew)
	{
		try
		{
			return abortIf();
		}
		catch (Exception ex)
		{
			if (!abortThrew)
			{
				Warn("RunCancellable '" + label + "' abortIf threw (abort disabled, watchdog still active): " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Cancellable.cs");
				abortThrew = true;
			}
			return false;
		}
	}

	private void TryCancel(AutoTask operation, string label)
	{
		try
		{
			operation.Cancel();
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception ex2)
		{
			Warn("RunCancellable '" + label + "' Cancel threw: " + ex2.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Cancellable.cs");
		}
	}

	private async Task<CofferStep> OpenCoffer(MapInProgress map, bool fresh)
	{
		EnterStep(TreasurePhase.Opening);
		Status = "Looking for the coffer";
		Vector3 spotPosition = map.Spot.Position;
		ulong[] skip = (fresh ? coffersBeforeDig.AsSpan(0, coffersBeforeDigCount).ToArray() : Array.Empty<ulong>());
		await WaitUntilTimed(() => TreasureCoffers.FindNearest(spotPosition, 60f, skip) != null, 10000, "coffer spawn");
		IGameObject gameObject = TreasureCoffers.FindNearest(spotPosition, 60f, skip);
		if (gameObject == null && skip.Length != 0)
		{
			gameObject = TreasureCoffers.FindNearest(spotPosition, 60f, default);
			if (gameObject != null)
			{
				Warn("Coffer: no new coffer appeared after the dig; trying the nearest one, which was there before it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			}
		}
		if (gameObject == null)
		{
			Warn($"Coffer: no treasure hunt coffer within {60f:F0}m of the spot after the dig.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			return (!CancelToken.IsCancellationRequested) ? CofferStep.NotFound : CofferStep.Cancelled;
		}
		map.CofferId = gameObject.GameObjectId;
		map.CofferEntityId = gameObject.EntityId;
		map.CofferPosition = gameObject.Position;
		Diag($"Coffer: {TreasureCoffers.Describe(map.CofferId)} at {FormatPosition(gameObject.Position)}, {Vector3.Distance(gameObject.Position, spotPosition):F1}m from the Level point{((fresh && skip.Length != 0) ? $", {skip.Length} other coffer(s) skipped" : string.Empty)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return CofferStep.Cancelled;
			}
			CofferStep cofferStep = await TryOpenCoffer(map, attempt);
			if (cofferStep != CofferStep.NotFound)
			{
				return cofferStep;
			}
			await DelayMs(1500);
		}
		Warn($"Coffer: could not open it after {3} attempts.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		return CofferStep.Unreachable;
	}

	private async Task<CofferStep> TryOpenCoffer(MapInProgress map, int attempt)
	{
		Status = "Opening the coffer";
		await FightOffAttackers("map-coffer");
		IGameObject target = await ApproachObject(() => ECommons.DalamudServices.Svc.Objects.SearchById(map.CofferId), $"coffer {map.CofferId:X}", "map-coffer");
		bool flag = target == null;
		if (!flag)
		{
			flag = !(await ReadyToInteract("map-coffer"));
		}
		if (flag)
		{
			Diag($"{"map-coffer"}: attempt {attempt} could not reach the coffer.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			return CofferStep.NotFound;
		}
		LogOffsetFrom("Coffer", map.Spot.Position);
		if (!(await HumanDelay(HumanAction.OpenCoffer, "map-coffer")))
		{
			return CofferStep.Cancelled;
		}
		long since = TreasureMessageWatcher.Now;
		await InteractWithObject(target, () => NpcInteraction.SelectYesnoOpen() || CofferOpenedSince(since) || NotOurCoffer(since), "map-coffer");
		if (NotOurCoffer(since))
		{
			Warn("map-coffer: the game says " + TreasureCoffers.Describe(map.CofferId) + " belongs to another player; leaving it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			return CofferStep.Unreachable;
		}
		if (!CofferOpenedSince(since))
		{
			if (!NpcInteraction.SelectYesnoOpen())
			{
				return CofferStep.NotFound;
			}
			string text = NpcInteraction.SelectYesnoText();
			if (!DigOps.IsCofferPrompt(text))
			{
				Warn("map-coffer: the confirmation '" + text + "' is not the coffer's; declining it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				NpcInteraction.AnswerNo();
				return CofferStep.PromptMismatch;
			}
			map.BagsBefore = BagSnapshot.Capture();
			map.CofferOpenedAtMs = TreasureMessageWatcher.Now;
			Diag("map-coffer: the coffer asks '" + text + "'; answering Yes.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			DialogDriver.Confirm();
		}
		else
		{
			MapInProgress mapInProgress = map;
			if (mapInProgress.BagsBefore == null)
			{
				mapInProgress.BagsBefore = BagSnapshot.Capture();
			}
			map.CofferOpenedAtMs = since;
		}
		long openedAt = map.CofferOpenedAtMs;
		TreasureCatalog catalog = Plugin.Instance.Catalog;
		await WaitUntilTimed(() => CofferOpenedSince(openedAt) || !HeldMapReader.TryRead(catalog, out var _), 6000, "coffer opened", 5);
		if (CancelToken.IsCancellationRequested)
		{
			return CofferStep.Cancelled;
		}
		if (!CofferOpenedSince(openedAt) && HeldMapReader.TryRead(catalog, out var _))
		{
			Diag("map-coffer: the map is still held and no trap sprang, so the coffer did not open.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			map.CofferOpenedAtMs = 0L;
			map.BagsBefore = null;
			return CofferStep.NotFound;
		}
		ReadHuntClock();
		string value = (Messages.TryGetLatest(CofferOpenedMessages, openedAt, out var message) ? TreasureLogMessages.NameOf(message.Id) : "no message yet");
		Diag($"{"map-coffer"}: the coffer opened ({value}); {TreasureCoffers.Describe(map.CofferId)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		return CofferStep.Opened;
	}

	private static bool CofferOpenedSince(long since)
	{
		TreasureMessage message;
		return Messages.TryGetLatest(CofferOpenedMessages, since, out message);
	}

	private static bool NotOurCoffer(long since)
	{
		return Messages.ArrivedSince(1246u, since);
	}

	private async Task<MapResult> FinishHunt(MapInProgress map)
	{
		for (int round = 1; round <= 3; round++)
		{
			switch (await FightGuards(map))
			{
			case FightEnd.TimedOut:
				return Conclude(map, map.Tier, MapOutcome.TimedOut);
			case FightEnd.Died:
				return Conclude(map, map.Tier, MapOutcome.Died);
			case FightEnd.Cancelled:
				return Conclude(map, map.Tier, MapOutcome.Cancelled);
			}
			switch (await UnlockCoffer(map, GuardsClearedAt(map)))
			{
			case UnlockStep.Unlocked:
				await LootCoffer(map);
				return Conclude(map, map.Tier, CancelToken.IsCancellationRequested ? MapOutcome.Cancelled : MapOutcome.Looted);
			case UnlockStep.Sealed:
				break;
			case UnlockStep.TimedOut:
				return Conclude(map, map.Tier, MapOutcome.TimedOut);
			case UnlockStep.KnockedOut:
				return Conclude(map, map.Tier, MapOutcome.Died);
			case UnlockStep.Cancelled:
				return Conclude(map, map.Tier, MapOutcome.Cancelled);
			default:
				return Conclude(map, map.Tier, MapOutcome.Unreachable);
			}
			Diag($"Coffer: still sealed after fight round {round}; back to the guards.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		}
		Warn($"Coffer: still sealed after {3} fights.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		return Conclude(map, map.Tier, MapOutcome.Unreachable);
	}

	private static long GuardsClearedAt(MapInProgress map)
	{
		if (!Messages.TryGetLatest(3765u, map.CofferOpenedAtMs, out var message))
		{
			return TreasureMessageWatcher.Now;
		}
		return message.AtMs;
	}

	private async Task<UnlockStep> UnlockCoffer(MapInProgress map, long clearedAtMs)
	{
		EnterStep(TreasurePhase.Looting);
		for (int attempt = 1; attempt <= 4; attempt++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return UnlockStep.Cancelled;
			}
			if (Messages.ArrivedSince(3755u, clearedAtMs))
			{
				return UnlockStep.Unlocked;
			}
			if (Messages.ArrivedSince(3752u, map.CofferOpenedAtMs))
			{
				return UnlockStep.TimedOut;
			}
			if (IsKnockedOut())
			{
				if (!(await RecoverInHunt(map)))
				{
					return CancelToken.IsCancellationRequested ? UnlockStep.Cancelled : UnlockStep.KnockedOut;
				}
				EnterStep(TreasurePhase.Looting);
			}
			if (TreasureCoffers.Gone(map.CofferId))
			{
				Warn("map-unlock: the coffer is gone before its lock opened.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				return UnlockStep.Gone;
			}
			Status = "Opening the coffer's lock";
			ReadHuntClock();
			await FightOffAttackers("map-unlock", 300000);
			IGameObject target = await ApproachObject(() => ECommons.DalamudServices.Svc.Objects.SearchById(map.CofferId), $"coffer {map.CofferId:X}", "map-unlock");
			bool flag = target == null;
			if (!flag)
			{
				flag = !(await ReadyToInteract("map-unlock"));
			}
			if (flag)
			{
				await DelayMs(1500);
				continue;
			}
			chestsBeforeUnlockCount = LootRolls.PendingChests(chestsBeforeUnlock);
			long since = TreasureMessageWatcher.Now;
			long bagsAtInteract = BagSnapshot.Fingerprint();
			bool bagsSpeakForCoffer = chestsBeforeUnlockCount == 0;
			uint cofferEntityId = map.CofferEntityId;
			Func<uint, bool> fromCoffer = (uint chest) => chest == cofferEntityId;
			await InteractWithObject(target, () => Messages.TryGetLatest(UnlockReplies, since, out var _) || NpcInteraction.SelectYesnoOpen() || OpenedQuietly(), "map-unlock");
			AnswerUnlockPrompt("map-unlock");
			await WaitUntilTimed(() => Messages.TryGetLatest(UnlockReplies, since, out var _) || OpenedQuietly(), 5000, "coffer lock answer", 5);
			if (Messages.TryGetLatest(UnlockReplies, since, out var message))
			{
				Diag($"{"map-unlock"}: the coffer answered {TreasureLogMessages.NameOf(message.Id)} ({TreasureCoffers.Describe(map.CofferId)}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				switch (message.Id)
				{
				case 3755u:
					return UnlockStep.Unlocked;
				case 3754u:
					return UnlockStep.Sealed;
				case 3752u:
					return UnlockStep.TimedOut;
				}
			}
			if (OpenedForSure())
			{
				Diag("map-unlock: the coffer opened without an unlock message (" + TreasureCoffers.Describe(map.CofferId) + ").", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				return UnlockStep.Unlocked;
			}
			if (TreasureCoffers.Gone(map.CofferId))
			{
				long openedAt = map.CofferOpenedAtMs;
				await WaitUntilTimed(() => Messages.ArrivedSince(3752u, openedAt), 2000, "hunt expiry after the fade", 5);
				if (Messages.ArrivedSince(3752u, openedAt))
				{
					Diag("map-unlock: the coffer faded because the hunt ran out.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
					return UnlockStep.TimedOut;
				}
				Diag("map-unlock: the coffer faded after the interaction with no word that the hunt ran out; taking it as opened.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				return UnlockStep.Unlocked;
			}
			await DelayMs(1500);
			bool OpenedForSure()
			{
				if (LootRolls.Pending(fromCoffer) <= 0)
				{
					if (bagsSpeakForCoffer)
					{
						return BagSnapshot.Fingerprint() != bagsAtInteract;
					}
					return false;
				}
				return true;
			}
			bool OpenedQuietly()
			{
				if (!OpenedForSure())
				{
					return TreasureCoffers.Gone(map.CofferId);
				}
				return true;
			}
		}
		Warn($"{"map-unlock"}: the coffer's lock did not open after {4} attempts.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		return UnlockStep.Unreachable;
	}

	private void AnswerUnlockPrompt(string scope)
	{
		if (NpcInteraction.SelectYesnoOpen())
		{
			string text = NpcInteraction.SelectYesnoText();
			if (DigOps.IsCofferPrompt(text))
			{
				Diag(scope + ": the coffer asks '" + text + "' again; answering Yes.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
				DialogDriver.Confirm();
			}
			else
			{
				Warn(scope + ": a confirmation '" + text + "' opened at the coffer; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
			}
		}
	}

	private async Task LootCoffer(MapInProgress map)
	{
		Status = "Looting the coffer";
		uint[] otherChests = chestsBeforeUnlock;
		int otherCount = chestsBeforeUnlockCount;
		uint chestEntityId = map.CofferEntityId;
		Func<uint, bool> fromCoffer = (uint chest) => chest == chestEntityId || Array.IndexOf(otherChests, chest, 0, otherCount) < 0;
		LootRoll choice = CurrentLootRoll();
		await WaitUntilTimed(() => LootRolls.Pending(fromCoffer) > 0 || NpcInteraction.IsAddonReady("NeedGreed"), 5000, "loot window", 10);
		NotePortal(map);
		int num = LootRolls.Pending(fromCoffer);
		Diag($"Loot: {num} item(s) to roll from coffer entity {chestEntityId:X}, window {(NpcInteraction.IsAddonReady("NeedGreed") ? "open" : "closed")}, roll setting {choice}; {LootRolls.Describe()}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		if (num > 0 && choice == LootRoll.Manual)
		{
			Diag("Loot: the rolls are left to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		}
		else if (num > 0 && !LootRolls.Available)
		{
			Warn("Loot: rolling is not available in this game version; the rolls are left to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
		}
		long nextRollAt = 0L;
		int rollRounds = 0;
		long lastFingerprint = BagSnapshot.Fingerprint();
		long quietSince = Environment.TickCount64;
		long deadline = Environment.TickCount64 + 15000;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
		{
			long tickCount = Environment.TickCount64;
			ReadHuntClock();
			num = LootRolls.Pending(fromCoffer);
			if (num > 0 && choice != LootRoll.Manual && rollRounds < 2 && tickCount >= nextRollAt)
			{
				LootRolls.Roll(choice, fromCoffer);
				rollRounds++;
				nextRollAt = tickCount + 3000;
			}
			long num2 = BagSnapshot.Fingerprint();
			if (num2 != lastFingerprint)
			{
				lastFingerprint = num2;
				quietSince = tickCount;
			}
			if ((num == 0 || choice == LootRoll.Manual || (rollRounds >= 2 && tickCount >= nextRollAt)) && tickCount - quietSince >= 2000)
			{
				break;
			}
			await NextFrame(10);
		}
		NotePortal(map);
		Diag($"Loot: settled with {LootRolls.Pending(fromCoffer)} item(s) still waiting on a roll; {LootRolls.Describe()}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Coffer.cs");
	}

	protected void HoldCombatMovement(string scope)
	{
		if (BossModIPC.Instance.HoldMovement())
		{
			Diag(scope + ": the combat plugin's automatic movement is paused while this plugin drives the character", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.CombatMovement.cs");
		}
	}

	protected async Task HoldCombatMovementAndSettle(string scope)
	{
		HoldCombatMovement(scope);
		if (!CancelToken.IsCancellationRequested)
		{
			await NextFrame(2);
		}
	}

	protected void ReleaseCombatMovement(string scope)
	{
		if (BossModIPC.Instance.ReleaseMovement())
		{
			Diag(scope + ": the combat plugin's automatic movement is back to your own setting", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.CombatMovement.cs");
		}
	}

	protected string DescribeOutsideMovement()
	{
		BossModIPC instance = BossModIPC.Instance;
		return $"combat plugin navigating {instance.IsNavigating()}, forcing movement {instance.IsForcingMovement()}, movement hold {instance.MovementHeld}, {ConditionTag()}";
	}

	protected void Diag(string message, [CallerFilePath] string callerFile = "")
	{
		RunLog.Info(message, callerFile);
	}

	protected void Warn(string message, [CallerFilePath] string callerFile = "")
	{
		RunLog.Warning(message, callerFile);
	}

	private protected virtual void OnPhaseChanged(TreasurePhase phase)
	{
	}

	protected new async Task DelayMs(int milliseconds)
	{
		long deadline = Environment.TickCount64 + milliseconds;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			await NextFrame(2);
		}
	}

	protected async Task<bool> HumanDelay(HumanAction action, string label, Func<bool>? abortIf = null)
	{
		int num = Humanizer.DrawDelayMs(action);
		if (num <= 0)
		{
			return !CancelToken.IsCancellationRequested;
		}
		RunLog.Debug($"{label}: waiting {num} ms before {Humanizer.Describe(action)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.cs");
		long deadline = Environment.TickCount64 + num;
		while (Environment.TickCount64 < deadline)
		{
			if (CancelToken.IsCancellationRequested || (abortIf != null && abortIf()))
			{
				return false;
			}
			await NextFrame(2);
		}
		return !CancelToken.IsCancellationRequested;
	}

	protected async Task RunWithStatusPinned(string label, Func<Task> work)
	{
		Status = label;
		IFramework.OnUpdateDelegate pin = (IFramework _) =>
		{
			Status = label;
		};
		ECommons.DalamudServices.Svc.Framework.Update += pin;
		try
		{
			await work();
		}
		finally
		{
			ECommons.DalamudServices.Svc.Framework.Update -= pin;
		}
	}

	protected async Task RunWithStatusFrom(AutoTask source, Func<Task> work)
	{
		IFramework.OnUpdateDelegate mirror = (IFramework _) =>
		{
			Status = source.Status;
		};
		ECommons.DalamudServices.Svc.Framework.Update += mirror;
		try
		{
			await work();
		}
		finally
		{
			ECommons.DalamudServices.Svc.Framework.Update -= mirror;
		}
	}

	protected async Task<bool> WaitUntilTimed(Func<bool> condition, int timeoutMs, string scope, int checkFrames = 30, bool logTimeout = true)
	{
		long deadline = Environment.TickCount64 + timeoutMs;
		bool threw = false;
		while (Environment.TickCount64 < deadline)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			if (ConditionHolds(condition, scope, ref threw))
			{
				return true;
			}
			await NextFrame(checkFrames);
		}
		if (logTimeout)
		{
			Diag($"WAIT TIMEOUT: '{scope}' not satisfied within {timeoutMs / 1000}s", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.cs");
		}
		return false;
	}

	protected async Task WaitForNavmeshReady(int timeoutMs, int pollFrames = 120)
	{
		NavmeshIPC navmesh = NavmeshIPC.Instance;
		if (navmesh.IsReady())
		{
			return;
		}
		long deadline = Environment.TickCount64 + timeoutMs;
		while (!navmesh.IsReady() && !CancelToken.IsCancellationRequested)
		{
			if (Environment.TickCount64 >= deadline)
			{
				Diag($"WAIT TIMEOUT: navmesh not ready within {timeoutMs / 1000}s; proceeding anyway", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.cs");
				break;
			}
			float num = navmesh.BuildProgress();
			Status = ((num >= 0f && num <= 1f) ? $"Please wait, the navmesh is loading ({num * 100f:F0}%)" : "Please wait, the navmesh is loading…");
			await NextFrame(pollFrames);
		}
	}

	private bool ConditionHolds(Func<bool> condition, string scope, ref bool threw)
	{
		try
		{
			return condition();
		}
		catch (Exception ex)
		{
			if (!threw)
			{
				Warn("WaitUntilTimed '" + scope + "' condition threw (treating as unsatisfied; will retry until timeout): " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.cs");
				threw = true;
			}
			return false;
		}
	}

	private protected async Task<DecipherIssue> DecipherMap(TreasureTier tier, DecipherRoute route)
	{
		TreasureCatalog catalog = Plugin.Instance.Catalog;
		using (CancelToken.Register(() =>
		{
			CloseDecipherWindowOnStop(catalog, tier);
		}))
		{
			DecipherIssue issue = DecipherIssue.None;
			for (int attempt = 1; attempt <= 2; attempt++)
			{
				Diag($"Decipher: {tier.Name} (rank {tier.Rank}, item {tier.TimewornItemId}) through the {route} route, attempt {attempt} of {2}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
				DecipherIssue decipherIssue = ((route != DecipherRoute.Direct) ? (await DecipherThroughMenu(catalog, tier)) : (await DecipherDirect(catalog, tier)));
				issue = decipherIssue;
				if (issue == DecipherIssue.None)
				{
					return DecipherIssue.None;
				}
				await CloseDecipherWindows(catalog, tier);
				if (CancelToken.IsCancellationRequested)
				{
					return DecipherIssue.Cancelled;
				}
				if (HoldsTier(catalog, in tier))
				{
					Diag($"Decipher: {issue}, but {tier.Name} is held now, so it went through.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
					return DecipherIssue.None;
				}
				if (!DecipherIssues.Retryable(issue) || attempt == 2)
				{
					break;
				}
				Diag($"Decipher: {issue}; trying once more.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
				await DelayMs(1500);
			}
			Warn($"Decipher: gave up on {tier.Name}: {issue}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
			return issue;
		}
	}

	private async Task<DecipherIssue> DecipherThroughMenu(TreasureCatalog catalog, TreasureTier tier)
	{
		long since = TreasureMessageWatcher.Now;
		uint value = DecipherOps.ActionStatus();
		bool value2 = DecipherOps.UseFromMenu();
		Diag($"Decipher: General Action 19 used (returned {value2}, action status {value}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		bool flag = await WaitUntilTimed(() => DecipherOps.MenuOpen() || FailureSince(since) != DecipherIssue.None, 5000, "decipher list", 3);
		DecipherIssue decipherIssue = FailureSince(since);
		if (decipherIssue != DecipherIssue.None)
		{
			return decipherIssue;
		}
		if (!flag)
		{
			return DecipherIssue.ListNotShown;
		}
		DecipherMenuMatch decipherMenuMatch = DecipherOps.IdentifyMenu(catalog);
		Diag($"Decipher: list open ({decipherMenuMatch}) with {DecipherOps.DescribeMenu()}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		if (decipherMenuMatch - 1 > DecipherMenuMatch.Titled)
		{
			return DecipherIssue.ListNotShown;
		}
		int entry = DecipherOps.FindMenuEntry(in tier);
		bool pickedByName = entry != -1;
		if (!pickedByName)
		{
			entry = DecipherOps.FindListedItem(tier.TimewornItemId);
			Diag($"Decipher: no entry reads '{tier.Name}'; the agent's list holds item {tier.TimewornItemId} at {entry}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		}
		if (entry == -1)
		{
			return DecipherIssue.MapNotListed;
		}
		if (!(await WaitUntilTimed(() => DecipherOps.SelectMenuEntry(entry), 2000, "decipher list pick", 1)))
		{
			return DecipherIssue.ListNotShown;
		}
		bool flag2 = await WaitUntilTimed(() => NpcInteraction.SelectYesnoOpen() || FailureSince(since) != DecipherIssue.None, 5000, "decipher prompt", 3);
		decipherIssue = FailureSince(since);
		if (decipherIssue != DecipherIssue.None)
		{
			return decipherIssue;
		}
		if (!flag2)
		{
			return DecipherIssue.PromptNotShown;
		}
		string text = NpcInteraction.SelectYesnoText();
		DecipherPromptMatch decipherPromptMatch = DecipherOps.MatchPrompt(text, in tier, catalog);
		Diag($"Decipher: the prompt '{text}' reads as {decipherPromptMatch}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		bool flag3 = decipherPromptMatch - 2 <= DecipherPromptMatch.TemplateOnly;
		if (flag3 || (decipherPromptMatch == DecipherPromptMatch.TemplateOnly && !pickedByName))
		{
			return DecipherIssue.PromptMismatch;
		}
		if (!DialogDriver.Confirm())
		{
			return DecipherIssue.PromptNotShown;
		}
		return await AwaitDeciphered(catalog, tier, since);
	}

	private async Task<DecipherIssue> DecipherDirect(TreasureCatalog catalog, TreasureTier tier)
	{
		if (!MapBag.TryFind(catalog, tier.Rank, out var map))
		{
			return DecipherIssue.NoMaps;
		}
		long now = TreasureMessageWatcher.Now;
		bool value = DecipherOps.UseDirect(map.Container, map.Slot);
		Diag($"Decipher: direct UseAction(Action {DecipherOps.ActionId}, the player, {map.Container} slot {map.Slot}) returned {value}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		return await AwaitDeciphered(catalog, tier, now);
	}

	private async Task<DecipherIssue> AwaitDeciphered(TreasureCatalog catalog, TreasureTier tier, long since)
	{
		await WaitUntilTimed(() => Deciphered(catalog, in tier, since) || FailureSince(since) != DecipherIssue.None, 10000, "decipher result", 3);
		if (Deciphered(catalog, in tier, since))
		{
			string value = ((Messages.TryGetLatest(3750u, since, out var message) && message.TryGetParameter(0, out var value2)) ? $"the game names item {value2}" : "no message yet");
			Diag($"Decipher: {tier.Name} deciphered, held now: {HoldsTier(catalog, in tier)}, {value}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
			return DecipherIssue.None;
		}
		DecipherIssue decipherIssue = FailureSince(since);
		return (decipherIssue != DecipherIssue.None) ? decipherIssue : DecipherIssue.NotConfirmed;
	}

	private async Task CloseDecipherWindows(TreasureCatalog catalog, TreasureTier tier)
	{
		if (CloseNextDecipherWindow(catalog, in tier))
		{
			Diag("Decipher: closing the decipher windows left open.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
			if (!(await WaitUntilTimed(() => !CloseNextDecipherWindow(catalog, in tier), 3000, "decipher windows closed", 3)) && !CancelToken.IsCancellationRequested)
			{
				NpcInteraction.Close("SelectIconString");
				Warn("Decipher: a decipher window stayed open after its own close; closed the list directly.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
			}
		}
	}

	private void CloseDecipherWindowOnStop(TreasureCatalog catalog, TreasureTier tier)
	{
		try
		{
			if (CloseNextDecipherWindow(catalog, in tier))
			{
				Diag("Decipher: stopped with a decipher window open; answered or closed it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
			}
		}
		catch (Exception ex)
		{
			Warn("Decipher: closing the decipher window on stop threw: " + ex.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Decipher.cs");
		}
	}

	private static bool CloseNextDecipherWindow(TreasureCatalog catalog, in TreasureTier tier)
	{
		if (NpcInteraction.SelectYesnoOpen() && DecipherOps.MatchPrompt(NpcInteraction.SelectYesnoText(), in tier, catalog) != DecipherPromptMatch.Unrelated)
		{
			NpcInteraction.AnswerNo();
			return true;
		}
		DecipherMenuMatch decipherMenuMatch = DecipherOps.IdentifyMenu(catalog);
		if (decipherMenuMatch - 1 <= DecipherMenuMatch.Titled)
		{
			DecipherOps.CloseMenu();
			return true;
		}
		return false;
	}

	private static bool Deciphered(TreasureCatalog catalog, in TreasureTier tier, long since)
	{
		if (!HoldsTier(catalog, in tier))
		{
			return Messages.ArrivedSince(3750u, since);
		}
		return true;
	}

	private static bool HoldsTier(TreasureCatalog catalog, in TreasureTier tier)
	{
		if (HeldMapReader.TryRead(catalog, out var held))
		{
			return held.Rank == tier.Rank;
		}
		return false;
	}

	private static DecipherIssue FailureSince(long since)
	{
		if (!Messages.TryGetLatest(DecipherIssues.FailureMessages, since, out var message))
		{
			return DecipherIssue.None;
		}
		return DecipherIssues.FromMessage(message.Id);
	}

	private async Task<DigResult> DigUp(MapInProgress map)
	{
		coffersBeforeDigCount = TreasureCoffers.Collect(map.Spot.Position, 60f, coffersBeforeDig);
		if (!map.CofferOpened)
		{
			Span<ulong> span = stackalloc ulong[8];
			map.PortalsBefore = span.Slice(0, TreasurePortals.Collect(map.Spot.Position, 60f, span)).ToArray();
		}
		int nearMisses = 0;
		int unanswered = 0;
		while (!CancelToken.IsCancellationRequested)
		{
			EnterStep(TreasurePhase.Digging);
			DigResult result = await DigOnce(map);
			if (result.Answer == DigAnswer.NoAnswer)
			{
				int num = unanswered + 1;
				unanswered = num;
				if (num >= 3)
				{
					Warn($"Dig: the game did not take the dig {unanswered} times; giving up.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
					return result;
				}
				await DelayMs(1500);
				continue;
			}
			if (result.Answer != DigAnswer.NotHere)
			{
				return result;
			}
			nearMisses++;
			switch (nearMisses)
			{
			case 1:
				await StepOntoSpot(map.Spot.Position);
				break;
			case 2:
				if (!(await TravelToSpotAgain(map)))
				{
					return new DigResult(CancelToken.IsCancellationRequested ? DigAnswer.Cancelled : DigAnswer.Unreachable);
				}
				break;
			default:
				Warn($"Dig: nothing found at {map.Spot.ZoneName} {FormatPosition(map.Spot.Position)} after stepping onto it and travelling there again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
				return result;
			}
		}
		return new DigResult(DigAnswer.Cancelled);
	}

	private async Task<DigResult> DigOnce(MapInProgress map)
	{
		await FightOffAttackers("map-dig");
		if (DigOps.RecastActive())
		{
			Status = "Waiting for Dig to be ready";
			await WaitUntilTimed(() => !DigOps.RecastActive(), 11000, "dig recast", 5);
		}
		if (CancelToken.IsCancellationRequested)
		{
			return new DigResult(DigAnswer.Cancelled);
		}
		if (!(await HumanDelay(HumanAction.Dig, "map-dig")))
		{
			return new DigResult(DigAnswer.Cancelled);
		}
		if (!(await GroundedForDig()))
		{
			return new DigResult(DigAnswer.Cancelled);
		}
		Status = "Digging for the coffer";
		LogOffsetFrom("Dig", map.Spot.Position);
		long since = TreasureMessageWatcher.Now;
		uint value = DigOps.ActionStatus();
		bool value2 = DigOps.Use();
		Diag($"Dig: General Action 20 used (returned {value2}, action status {value}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		await WaitUntilTimed(() => Messages.TryGetLatest(DigReplies, since, out var _), 5000, "dig answer", 5);
		if (!Messages.TryGetLatest(DigReplies, since, out var message))
		{
			return new DigResult(DigAnswer.NoAnswer);
		}
		bool flag = message.TryGetParameter(0, out var value3) && value3 == 1;
		Diag($"Dig: the game answered {TreasureLogMessages.NameOf(message.Id)} ({(flag ? "a portal" : "a coffer or nothing")}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		return message.Id switch
		{
			3759u => new DigResult(flag ? DigAnswer.Portal : DigAnswer.Found, MapRefusal.None, Fresh: true), 
			3761u => new DigResult(flag ? DigAnswer.Portal : DigAnswer.Found), 
			3751u => new DigResult(DigAnswer.NotHere), 
			3760u => new DigResult(DigAnswer.NoMap), 
			579u => new DigResult(DigAnswer.NoAnswer), 
			_ => new DigResult(DigAnswer.Refused, MapOutcomes.FromDigMessage(message.Id)), 
		};
	}

	private async Task<bool> GroundedForDig()
	{
		bool flag = ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted];
		if (flag)
		{
			flag = !(await SafeDismount("map-dig-ground"));
		}
		if (flag)
		{
			Diag("map-dig-ground: still mounted before the dig (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		}
		if (!(await SettleOnGround("map-dig-ground")))
		{
			Diag("map-dig-ground: not settled on the ground before the dig (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		}
		uint status = DigOps.ActionStatus();
		flag = status != 0;
		if (flag)
		{
			flag = !(await WaitUntilTimed(() => DigOps.ActionStatus() == 0, 3000, "map-dig-ground", 5));
		}
		if (flag)
		{
			Diag($"{"map-dig-ground"}: the game still reports Dig unusable (status {status}); digging anyway", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		}
		return !CancelToken.IsCancellationRequested;
	}

	private async Task StepOntoSpot(Vector3 point)
	{
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3 point2 = point;
		point2.Y = point.Y + 3f;
		Vector3 floor = instance.PointOnFloor(point2, allowUnlandable: true, 3f) ?? point;
		Status = "Stepping onto the dig spot";
		Diag($"Dig: nothing here; stepping {DistanceTo(floor):F1}m onto the spot's own point at {FormatPosition(floor)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		MoveOp step = new MoveOp((MoveOp move) => move.MoveInZone(floor, walkMovement.WithTolerance(0.3f), null));
		await RunCancellable(step, 15000, "map-dig-step", StuckDetector.MoveStallAbort("map-dig-step"));
		Exception fault = step.Fault;
		if (fault != null)
		{
			Diag("map-dig-step: faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		}
	}

	private async Task<bool> TravelToSpotAgain(MapInProgress map)
	{
		if (HeldSpot.Read(Plugin.Instance.Catalog, out var _, out var tier, out var spot) == HeldSpotState.Resolved && tier.Rank == map.Tier.Rank && spot.LevelId != map.Spot.LevelId)
		{
			Diag($"Dig: the held map now points at Level {spot.LevelId} instead of {map.Spot.LevelId}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
			map.Spot = spot;
		}
		Diag($"Dig: still nothing at the spot; travelling to {map.Spot.ZoneName} {FormatPosition(map.Spot.Position)} afresh.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		return await ReachSpot(map.Spot);
	}

	private void LogOffsetFrom(string label, Vector3 point)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer != null)
		{
			Vector3 position = localPlayer.Position;
			Diag($"{label}: standing {GroundDistance.Between(position, point):F1}m across and {position.Y - point.Y:F1}m above the Level point ({ConditionTag()}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dig.cs");
		}
	}

	private protected async Task<DungeonResult> RunDungeon(TreasureSession session, TreasureProgress progress, TreasureDungeonHandler handler)
	{
		DungeonFault = null;
		DungeonInProgress activeDungeon = session.ActiveDungeon;
		DungeonInProgress dungeon = (session.ActiveDungeon = ((activeDungeon != null && activeDungeon.Profile.Key == handler.Profile.Key && activeDungeon.ZoneEntry == DutyWatcher.ZoneEntry) ? activeDungeon : new DungeonInProgress(handler.Profile)));
		DungeonInProgress dungeonInProgress = dungeon;
		if (dungeonInProgress.BagsBefore == null)
		{
			dungeonInProgress.BagsBefore = BagSnapshot.Capture();
		}
		mapProgress = progress;
		DungeonContext context = new DungeonContext(this, dungeon);
		DungeonOutcome dungeonOutcome;
		try
		{
			dungeonOutcome = await PlayDungeon(handler, context);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException) && !CancelToken.IsCancellationRequested)
		{
			DungeonFault = ex;
			dungeonOutcome = DungeonOutcome.Faulted;
		}
		finally
		{
			mapProgress = null;
		}
		if (CancelToken.IsCancellationRequested)
		{
			dungeonOutcome = DungeonOutcome.Cancelled;
		}
		(int Gil, ImmutableArray<ItemGain> Items) tuple = BagSnapshot.Gains(dungeon.BagsBefore, BagSnapshot.Capture());
		int item = tuple.Gil;
		ImmutableArray<ItemGain> item2 = tuple.Items;
		DungeonResult result = new DungeonResult(dungeon.Profile, dungeonOutcome, dungeon.RoundReached, item, item2, TimeSpan.FromMilliseconds(Environment.TickCount64 - dungeon.StartedAtMs));
		if (!DungeonOutcomes.Final(dungeonOutcome))
		{
			Diag($"Dungeon: {dungeon.Profile.Key} {dungeonOutcome} in round {dungeon.Round}; the session keeps it for a resume.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			return result;
		}
		session.ActiveDungeon = null;
		session.RecordDungeon(in result);
		LootCleanup.Note(dungeon.CleanupBlocked ? null : dungeon.BagsBefore);
		Diag($"Dungeon: {dungeon.Profile.Key} ended {dungeonOutcome} in round {dungeon.Round} of {dungeon.Profile.Rounds} (reached {dungeon.RoundReached}), {item} gil, {result.ItemCount} items in {item2.Length} stacks, {result.Duration.TotalSeconds:F0}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		AnnounceDungeon(in result);
		return result;
	}

	private async Task<DungeonOutcome> PlayDungeon(TreasureDungeonHandler handler, DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		DungeonProfile profile = dungeon.Profile;
		Diag($"Dungeon: {profile.Key} (territory {profile.TerritoryId}, {profile.Kind}, {profile.Rounds} rounds, round {dungeon.Round} now){(profile.Verified ? string.Empty : ", not yet checked in game")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatStarted, TerritoryNames.Of(profile.TerritoryId)));
		if (!profile.Verified)
		{
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatUnverified));
		}
		await HoldCombatMovementAndSettle("dungeon");
		await ResumeTransit(handler, context);
		long idleSince = 0L;
		int advanceFailures = 0;
		int notReadyAdvances = 0;
		DungeonStep lastStep = DungeonStep.Idle;
		long lootFingerprint = 0L;
		long nextPostCofferScanAt = 0L;
		while (true)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return DungeonOutcome.Cancelled;
			}
			if (context.Zoning)
			{
				await NextFrame(10);
				continue;
			}
			if (!context.InDungeon)
			{
				return HowItEnded(dungeon);
			}
			lootFingerprint = PreviewDungeonLoot(dungeon, lootFingerprint);
			if (PartyPresence.InParty() && !Plugin.Instance.Configuration.PartyEnterPortal)
			{
				Warn("Dungeon: the character is in a party; the run only clears dungeons solo.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				return DungeonOutcome.InParty;
			}
			if (IsKnockedOut())
			{
				break;
			}
			if (Plugin.Instance.Configuration.VaultPauseOnFever && context.Profile.Key == "vault-oneiron" && VaultSpoiler.FeverDreamPredicted)
			{
				VaultSpoiler.ConsumeFeverDream();
				await PauseForVaultFever(context);
				continue;
			}
			long now = Environment.TickCount64;
			long sinceCoffer = now - dungeon.LastCofferInteractionAtMs;
			if (sinceCoffer >= 0 && sinceCoffer <= 8000)
			{
				if (now >= nextPostCofferScanAt)
				{
					nextPostCofferScanAt = now + 1000;
					Diag($"dungeon-scan: post-coffer +{sinceCoffer}ms in round {dungeon.Round}, fieldBusy {context.FieldBusy()}; {DescribeDungeonEnemyScan(context)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				}
			}
			else
			{
				nextPostCofferScanAt = 0L;
			}
			DungeonStep dungeonStep = Decide(handler, context, idleSince);
			if (dungeonStep != lastStep)
			{
				Diag($"Dungeon: round {dungeon.Round}, next step {dungeonStep}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				lastStep = dungeonStep;
			}
			if (dungeonStep != DungeonStep.Idle)
			{
				idleSince = 0L;
				dungeon.LastBusyAtMs = Environment.TickCount64;
			}
			if (dungeonStep <= DungeonStep.Coffer)
			{
				dungeon.NoteRoundReached();
			}
			switch (dungeonStep)
			{
			case DungeonStep.Lure:
				await handler.AnswerLure(context);
				break;
			case DungeonStep.Bonus:
				if (profile.Key == "vault-oneiron" && Plugin.Instance.Configuration.VaultFeverSacks)
				{
					await CollectBonusSacks(context);
				}
				else if (CombatPluginCollectsSacks(profile))
				{
					await LeaveBonusRoundToCombatPlugin(context);
				}
				else if (profile.HasSacks)
				{
					await CollectBonusSacks(context);
				}
				else
				{
					await WaitOutBonusRound(context);
				}
				break;
			case DungeonStep.Fight:
				await handler.Fight(context);
				break;
			case DungeonStep.Loot:
				await handler.SettleLoot(context);
				break;
			case DungeonStep.Coffer:
			{
				IGameObject gameObject = DungeonField.NearestCoffer(dungeon, 3);
				if (gameObject != null)
				{
					dungeon.NoteCofferInteraction(gameObject.GameObjectId);
					await handler.OpenCoffer(context, gameObject);
				}
				break;
			}
			case DungeonStep.Advance:
			{
				Diag($"dungeon-scan: before advancing in round {dungeon.Round}, ready {handler.ReadyToAdvance(dungeon)}, advanceObjects {DungeonField.AdvanceObjects(dungeon.Profile).Count}, cofferInteractions {dungeon.CofferInteractionsThisRound}; {DescribeDungeonEnemyScan(context)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				await TopUpConsumables();
				AdvanceResult advanceResult = await AdvanceDungeon(handler, context);
				if (advanceResult == AdvanceResult.NotReady || advanceResult == AdvanceResult.Failed)
				{
					Diag($"dungeon-scan: advance ended {advanceResult} in round {dungeon.Round}; {DescribeDungeonEnemyScan(context)}; {context.DescribeTransitionState()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				}
				int num;
				switch (advanceResult)
				{
				case AdvanceResult.Expelled:
					return (await WaitForExpulsionToLeave(context)) ? DungeonOutcome.Expelled : DungeonOutcome.Stuck;
				default:
					num = 0;
					break;
				case AdvanceResult.Failed:
					num = advanceFailures + 1;
					break;
				}
				advanceFailures = num;
				if (advanceFailures >= 3)
				{
					Warn($"Dungeon: the advance failed {advanceFailures} times in a row.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					return DungeonOutcome.Stuck;
				}
				notReadyAdvances = ((advanceResult == AdvanceResult.NotReady) ? (notReadyAdvances + 1) : 0);
				if (notReadyAdvances >= 12)
				{
					Warn($"Dungeon: the way on stayed locked through {notReadyAdvances} tries in round {dungeon.Round}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatStuck));
					return DungeonOutcome.Stuck;
				}
				break;
			}
			case DungeonStep.Leave:
				if (await handler.Leave(context))
				{
					await WaitUntilTimed(() => !context.InDungeon, 15000, "left the dungeon");
					return context.InDungeon ? DungeonOutcome.Stuck : DungeonOutcome.Cleared;
				}
				return DungeonOutcome.Stuck;
			default:
			{
				long tickCount = Environment.TickCount64;
				if (idleSince == 0L)
				{
					idleSince = tickCount;
				}
				else if (tickCount - idleSince >= 25000)
				{
					Warn($"Dungeon: nothing to act on for {25}s in round {dungeon.Round}; {DescribeField(context)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatStuck));
					return DungeonOutcome.Stuck;
				}
				Status = "Waiting for the dungeon";
				await NextFrame(10);
				break;
			}
			}
		}
		Diag($"Dungeon: knocked out in round {dungeon.Round}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		await RecoverFromKnockout();
		return CancelToken.IsCancellationRequested ? DungeonOutcome.Cancelled : DungeonOutcome.Died;
	}

	private static long PreviewDungeonLoot(DungeonInProgress dungeon, long seen)
	{
		Dictionary<uint, int> bagsBefore = dungeon.BagsBefore;
		if (bagsBefore == null || dungeon.CleanupBlocked || !Plugin.Instance.Configuration.AutoDiscard)
		{
			return seen;
		}
		long num = BagSnapshot.Fingerprint();
		if (num == seen)
		{
			return seen;
		}
		LootCleanup.ShowPreview(bagsBefore);
		return num;
	}

	private DungeonStep Decide(TreasureDungeonHandler handler, DungeonContext context, long idleSince)
	{
		DungeonInProgress dungeon = context.Dungeon;
		if (LureOngoing(dungeon))
		{
			return DungeonStep.Lure;
		}
		if (BonusRoundOn(dungeon))
		{
			return DungeonStep.Bonus;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] || context.NearestEnemy(out var _) != null)
		{
			return DungeonStep.Fight;
		}
		if (CurrentLootRoll() != LootRoll.Manual && Environment.TickCount64 >= dungeon.LootNotBeforeMs && LootRolls.Pending((uint _) => true) > 0)
		{
			return DungeonStep.Loot;
		}
		if (DungeonField.NearestCoffer(dungeon, 3) != null)
		{
			return DungeonStep.Coffer;
		}
		if (handler.MoreRounds(dungeon))
		{
			if (!handler.ReadyToAdvance(dungeon) || !DungeonField.AnyAdvanceObject(dungeon.Profile))
			{
				return DungeonStep.Idle;
			}
			return DungeonStep.Advance;
		}
		if (idleSince == 0L || Environment.TickCount64 - idleSince < 5000 || dungeon.CofferInteractionsThisRound <= 0)
		{
			return DungeonStep.Idle;
		}
		return DungeonStep.Leave;
	}

	private async Task<AdvanceResult> AdvanceDungeon(TreasureDungeonHandler handler, DungeonContext context)
	{
		EnterStep(TreasurePhase.Travelling);
		AdvanceOutcome advanceOutcome = await handler.AdvanceRound(context);
		AdvanceResult result = advanceOutcome.Result;
		if (result - 2 <= AdvanceResult.Expelled)
		{
			context.Dungeon.AdvanceNotBeforeMs = Environment.TickCount64 + 5000;
		}
		if (advanceOutcome.Result != AdvanceResult.NextRound)
		{
			return advanceOutcome.Result;
		}
		context.Dungeon.PendingTransit = advanceOutcome;
		context.Dungeon.BeginRound(advanceOutcome.NextRound);
		await handler.TransitRound(context, advanceOutcome);
		if (!CancelToken.IsCancellationRequested)
		{
			context.Dungeon.PendingTransit = null;
		}
		return AdvanceResult.NextRound;
	}

	private async Task<bool> WaitForExpulsionToLeave(DungeonContext context)
	{
		const int expulsionWaitMs = 30000;
		long startedAt = Environment.TickCount64;
		long deadline = startedAt + expulsionWaitMs;
		bool lastZoning = context.Zoning;
		var lastTerritory = ECommons.DalamudServices.Svc.ClientState.TerritoryType;
		long lastHeartbeatAt = startedAt;
		Diag($"dungeon-expel-diag: expulsion reported in round {context.Dungeon.Round}; waiting up to {expulsionWaitMs / 1000}s to leave. {context.DescribeTransitionState()}, inContent {DutyWatcher.InContent()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
		{
			if (!context.InDungeon)
			{
				Diag($"dungeon-expel-diag: left the dungeon after {Environment.TickCount64 - startedAt}ms. {context.DescribeTransitionState()}, inContent {DutyWatcher.InContent()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				return true;
			}
			bool zoning = context.Zoning;
			var territory = ECommons.DalamudServices.Svc.ClientState.TerritoryType;
			if (zoning != lastZoning || !territory.Equals(lastTerritory))
			{
				Diag($"dungeon-expel-diag: +{Environment.TickCount64 - startedAt}ms transition zoning {lastZoning}->{zoning}, territory {lastTerritory}->{territory}. {context.DescribeTransitionState()}, inContent {DutyWatcher.InContent()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				lastZoning = zoning;
				lastTerritory = territory;
			}
			if (Environment.TickCount64 - lastHeartbeatAt >= 3000)
			{
				lastHeartbeatAt = Environment.TickCount64;
				Diag($"dungeon-expel-diag: +{Environment.TickCount64 - startedAt}ms still inside. {context.DescribeTransitionState()}, inContent {DutyWatcher.InContent()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
			await NextFrame(30);
		}
		bool left = !context.InDungeon;
		string message = $"dungeon-expel-diag: {(left ? "left" : "still inside")} after {Environment.TickCount64 - startedAt}ms (cancelled {CancelToken.IsCancellationRequested}). {context.DescribeTransitionState()}, inContent {DutyWatcher.InContent()}";
		if (left)
		{
			Diag(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		else
		{
			Warn(message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		return left;
	}

	private async Task ResumeTransit(TreasureDungeonHandler handler, DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		AdvanceOutcome? pendingTransit = dungeon.PendingTransit;
		if (pendingTransit.HasValue)
		{
			AdvanceOutcome valueOrDefault = pendingTransit.GetValueOrDefault();
			if (dungeon.Profile.Kind == DungeonKind.Gate && Vector3.Distance(DungeonField.PlayerPosition, valueOrDefault.At) > 30f)
			{
				Diag($"Dungeon: the transit to round {dungeon.Round} was cut short, but the character is past the gate already.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
			else
			{
				Diag($"Dungeon: picking up the transit to round {dungeon.Round} that a pause cut short.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				await handler.TransitRound(context, valueOrDefault);
			}
			if (!CancelToken.IsCancellationRequested)
			{
				dungeon.PendingTransit = null;
			}
		}
	}

	private DungeonOutcome HowItEnded(DungeonInProgress dungeon)
	{
		if (dungeon.LeaveRequested)
		{
			return DungeonOutcome.Cleared;
		}
		bool flag = Messages.TryGetLatest(DungeonLogMessages.Expelled, dungeon.StartedAtMs, out var message);
		Diag($"Dungeon: out of {dungeon.Profile.Key} in round {dungeon.Round} ({(flag ? DungeonLogMessages.NameOf(message.Id) : "no word from the game")}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		if (!flag)
		{
			return DungeonOutcome.Left;
		}
		return DungeonOutcome.Expelled;
	}

	private static bool BonusRoundOn(DungeonInProgress dungeon)
	{
		if (Messages.TryGetLatest(11262u, dungeon.RoundStartedAtMs, out var message) && Environment.TickCount64 - message.AtMs < 120000 && !Messages.ArrivedSince(11265u, message.AtMs))
		{
			return !Messages.ArrivedSince(11274u, message.AtMs);
		}
		return false;
	}

	private static bool CombatPluginCollectsSacks(DungeonProfile profile)
	{
		foreach (uint item in profile.GoldSackBaseIds.Concat(profile.SilverSackBaseIds))
		{
			if (BossModIPC.Instance.HasModuleFor(item))
			{
				return true;
			}
		}
		return false;
	}

	private async Task LeaveBonusRoundToCombatPlugin(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		if (!dungeon.BonusNoticeShown)
		{
			dungeon.BonusNoticeShown = true;
			Diag("Dungeon: a bonus round began; the combat plugin's module picks up its sacks.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		EnterStep(TreasurePhase.Fighting);
		Status = "Bonus round: the combat plugin picks up the sacks";
		EnsureCombatPreset();
		ReleaseCombatMovement("dungeon-sacks");
		long deadline = Environment.TickCount64 + 120000;
		try
		{
			while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline && context.InDungeon && !context.Zoning && !IsKnockedOut() && BonusRoundOn(dungeon))
			{
				await KeepPresetFighting("dungeon-sacks");
				await NextFrame(10);
			}
		}
		finally
		{
			BossModIPC.Instance.ClearActive();
			HoldCombatMovement("dungeon-sacks");
		}
		Diag("dungeon-sacks: the bonus round is over; " + DescribeField(context) + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
	}

	private async Task PauseForVaultFever(DungeonContext context)
	{
		Diag("Dungeon: the vault's slot landed three coffers; pausing all automation for the fever dream.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		EnterStep(TreasurePhase.Fighting);
		Status = Loc.T(L.Dungeon.StatusFeverPause);
		ReleaseCombatMovement("dungeon-fever-pause");
		BossModIPC.Instance.ClearActive();
		long deadline = Environment.TickCount64 + 1800000;
		try
		{
			while (!CancelToken.IsCancellationRequested && context.InDungeon && !context.Zoning && !IsKnockedOut() && Environment.TickCount64 < deadline)
			{
				Status = Loc.T(L.Dungeon.StatusFeverPause);
				await NextFrame(15);
			}
		}
		finally
		{
			Diag("Dungeon: the fever-dream pause is over; back to automation.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
	}

	private async Task CollectBonusSacks(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		if (!dungeon.BonusNoticeShown)
		{
			dungeon.BonusNoticeShown = true;
			Diag("Dungeon: a bonus round began; picking up its sacks.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		EnterStep(TreasurePhase.Fighting);
		Status = "Bonus round: picking up sacks";
		HoldCombatMovement("dungeon-sacks");
		bool vaultSacks = dungeon.Profile.Key == "vault-oneiron";
		Dictionary<ulong, Vector3> skipped = new Dictionary<ulong, Vector3>();
		int picked = 0;
		long deadline = Environment.TickCount64 + 120000;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline && context.InDungeon && !context.Zoning && !IsKnockedOut() && BonusRoundOn(dungeon))
		{
			if (vaultSacks)
			{
				Vector3? dodge = VaultFever.DodgePoint();
				if (dodge != null)
				{
					await context.WalkTo(dodge.Value, 0.8f, static () => !VaultFever.PlayerThreatened(), 6000, "dungeon-sacks");
					continue;
				}
			}
			IGameObject gameObject = DungeonField.NextSack(dungeon.Profile, skipped, !vaultSacks, vaultSacks ? VaultFever.PositionInDanger : null);
			if (gameObject == null)
			{
				await NextFrame(5);
				continue;
			}
			ulong sackId = gameObject.GameObjectId;
			Vector3 position = gameObject.Position;
			await context.WalkTo(position, vaultSacks ? 0.4f : 0.6f, () => Taken() || (vaultSacks && VaultFever.PlayerThreatened()), 10000, "dungeon-sacks");
			if (vaultSacks && VaultFever.PlayerThreatened())
			{
				continue;
			}
			if (Taken())
			{
				picked++;
				continue;
			}
			if (!WithinReach(position, 1.2f))
			{
				Diag($"{"dungeon-sacks"}: could not reach sack {sackId:X} at ({position.X:F1}, {position.Y:F1}, {position.Z:F1}); leaving it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				skipped[sackId] = position;
				continue;
			}
			if (await WaitUntilTimed(() => Taken() || (vaultSacks && VaultFever.PlayerThreatened()), vaultSacks ? 300 : 1200, "sack picked up", vaultSacks ? 3 : 30))
			{
				if (vaultSacks && VaultFever.PlayerThreatened())
				{
					continue;
				}
				if (Taken())
				{
					picked++;
					continue;
				}
			}
			IGameObject gameObject2 = ECommons.DalamudServices.Svc.Objects.SearchById(sackId);
			if (gameObject2 != null && gameObject2.IsTargetable)
			{
				Diag($"{"dungeon-sacks"}: standing on sack {sackId:X} did not pick it up; interacting with it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				await InteractWithObject(gameObject2, () => Taken() || (vaultSacks && VaultFever.PlayerThreatened()), "dungeon-sacks");
				if (vaultSacks && VaultFever.PlayerThreatened())
				{
					continue;
				}
				if (Taken())
				{
					picked++;
					continue;
				}
			}
			skipped[sackId] = position;
			bool Taken()
			{
				IGameObject gameObject3 = ECommons.DalamudServices.Svc.Objects.SearchById(sackId);
				if (gameObject3 == null)
				{
					return true;
				}
				if (!vaultSacks && !gameObject3.IsTargetable)
				{
					return true;
				}
				return DungeonField.SackMoved(gameObject3, position);
			}
		}
		Diag($"{"dungeon-sacks"}: the bonus round is over; {picked} sack(s) picked up, {skipped.Count} left.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
	}

	private async Task WaitOutBonusRound(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		if (!dungeon.BonusNoticeShown)
		{
			dungeon.BonusNoticeShown = true;
			Diag("Dungeon: a bonus round began; it is left to the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatBonusRound));
		}
		Status = "Bonus round: up to you";
		await WaitUntilTimed(() => !BonusRoundOn(dungeon) || !context.InDungeon, 120000, "bonus round over");
	}

	private async Task DungeonOpenCoffer(DungeonContext context, IGameObject coffer)
	{
		EnterStep(TreasurePhase.Opening);
		Status = "Opening the coffer";
		ulong cofferId = coffer.GameObjectId;
		bool listedCoffer = coffer.ObjectKind == ObjectKind.EventObj && context.Profile.IsCoffer(coffer.BaseId);
		Diag($"{"dungeon-coffer"}: {coffer.ObjectKind} base {coffer.BaseId} '{coffer.Name}' ({cofferId:X}), interaction {context.Dungeon.CofferInteractions(cofferId)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		if (!(await HumanDelay(HumanAction.OpenCoffer, "dungeon-coffer")))
		{
			return;
		}
		long since = TreasureMessageWatcher.Now;
		bool cofferInteracted = await context.Interact(() => ECommons.DalamudServices.Svc.Objects.SearchById(cofferId), $"coffer {cofferId:X}", Answered, "dungeon-coffer");
		context.Dungeon.NoteCofferInteractionFinished(listedCoffer);
		Diag($"dungeon-scan: coffer {cofferId:X} interaction sequence returned {cofferInteracted} after {TreasureMessageWatcher.Now - since}ms in round {context.Dungeon.Round}, fieldBusy {context.FieldBusy()}; {DescribeDungeonEnemyScan(context)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		if (NpcInteraction.SelectYesnoOpen())
		{
			string text = NpcInteraction.SelectYesnoText();
			if (listedCoffer || DigOps.IsCofferPrompt(text))
			{
				context.ConfirmPrompt("dungeon-coffer", interacted: true, openBefore: false);
			}
			else
			{
				Warn("dungeon-coffer: the coffer asks '" + text + "', which is not the coffer's known question; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
		}
		await WaitUntilTimed(() => context.FieldBusy() || (!listedCoffer && !(ECommons.DalamudServices.Svc.Objects.SearchById(cofferId)?.IsTargetable ?? false)), 6000, "coffer answer");
		Diag($"dungeon-scan: after coffer interaction in round {context.Dungeon.Round}, fieldBusy {context.FieldBusy()}, cofferInteractions {context.Dungeon.CofferInteractionsThisRound}; {DescribeDungeonEnemyScan(context)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		string value = (Messages.TryGetLatest(6967u, since, out var _) ? ", the lure is set" : string.Empty);
		AutoCommon autoCommon = this;
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(41, 4);
		defaultInterpolatedStringHandler.AppendFormatted("dungeon-coffer");
		defaultInterpolatedStringHandler.AppendLiteral(": after the interaction the coffer is ");
		IGameObject gameObject = ECommons.DalamudServices.Svc.Objects.SearchById(cofferId);
		defaultInterpolatedStringHandler.AppendFormatted((gameObject != null && gameObject.IsTargetable) ? "still targetable" : "gone or untargetable");
		defaultInterpolatedStringHandler.AppendFormatted(value);
		defaultInterpolatedStringHandler.AppendLiteral("; ");
		defaultInterpolatedStringHandler.AppendFormatted(DescribeField(context));
		defaultInterpolatedStringHandler.AppendLiteral(".");
		autoCommon.Diag(defaultInterpolatedStringHandler.ToStringAndClear(), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		bool Answered()
		{
			if (!context.FieldBusy() && !NpcInteraction.SelectYesnoOpen())
			{
				return !(ECommons.DalamudServices.Svc.Objects.SearchById(cofferId)?.IsTargetable ?? false);
			}
			return true;
		}
	}

	private async Task FightDungeonField(DungeonContext context)
	{
		EnterStep(TreasurePhase.Fighting);
		Status = "Fighting";
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			await HumanDelay(HumanAction.Engage, "dungeon-fight", EngageAtOnce);
		}
		EnsureCombatPreset();
		bool modernCombatPreset = BossModIPC.Instance.UsesModernMovementOnlyPreset();
		ReleaseCombatMovement("dungeon-fight");
		long deadline = Environment.TickCount64 + 600000;
		long quietSince = 0L;
		try
		{
			while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline)
			{
				if (IsKnockedOut() || context.Zoning || !context.InDungeon || LureOngoing(context.Dungeon))
				{
					return;
				}
				if (context.Profile.HasSacks && BonusRoundOn(context.Dungeon))
				{
					Diag("dungeon-fight: a bonus round began; leaving the fight for its sacks.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					return;
				}
				IBattleNpc enemy = context.NearestEnemy(out var enemies);
				bool inCombat = ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat];
				ShowFight(context.Dungeon.Round, enemies);
				if (enemies == 0 && !inCombat)
				{
					long tickCount = Environment.TickCount64;
					if (quietSince == 0L)
					{
						quietSince = tickCount;
					}
					else if (tickCount - quietSince >= 3000)
					{
						Diag($"dungeon-fight: the field is clear; {DescribeDungeonEnemyScan(context)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
						return;
					}
				}
				else
				{
					quietSince = 0L;
				}
				await KeepPresetFighting("dungeon-fight");
				IGameObject target = ECommons.DalamudServices.Svc.Targets.Target;
				if (target != null && target.IsDead)
				{
					ECommons.DalamudServices.Svc.Targets.Target = null;
				}
				if (FocusTankThreat(context, "dungeon-fight", modernCombatPreset))
				{
					await NextFrame(15);
					continue;
				}
				if (FocusPriorityEnemy(context, "dungeon-fight", enemy))
				{
					await NextFrame(15);
					continue;
				}
				if (!inCombat && ECommons.DalamudServices.Svc.Targets.Target == null && enemy != null)
				{
					Diag($"{"dungeon-fight"}: targeting {enemy.Name} ({enemy.GameObjectId:X}), {enemies} enemy(ies) near.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
					ECommons.DalamudServices.Svc.Targets.Target = enemy;
				}
				await NextFrame(15);
			}
			if (!CancelToken.IsCancellationRequested)
			{
				Warn($"{"dungeon-fight"}: still fighting after {600}s; looking at the field again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
		}
		finally
		{
			ReleasePriorityTargeting("dungeon-fight");
			BossModIPC.Instance.ClearActive();
			HoldCombatMovement("dungeon-fight");
		}
	}

	private bool FocusTankThreat(DungeonContext context, string scope, bool modernCombatPreset)
	{
		if (!modernCombatPreset)
		{
			return false;
		}
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null || localPlayer.IsDead || !IsTankClassJob(localPlayer.ClassJob.RowId))
		{
			return false;
		}
		IBattleNpc threat = null;
		IPlayerCharacter threatened = null;
		float closest = float.MaxValue;
		int bestRank = int.MaxValue;
		IObjectTable objects = ECommons.DalamudServices.Svc.Objects;
		ulong currentTargetId = ECommons.DalamudServices.Svc.Targets.Target?.GameObjectId ?? 0;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (!(gameObject is IBattleNpc { BattleNpcKind: BattleNpcSubKind.Combatant } battleNpc) || !gameObject.IsTargetable || gameObject.IsDead || battleNpc.CurrentHp == 0 || !battleNpc.IsHostile() || battleNpc.TargetObjectId == localPlayer.GameObjectId)
			{
				continue;
			}
			float distanceSquared = Vector3.DistanceSquared(localPlayer.Position, battleNpc.Position);
			if (distanceSquared > 2025f)
			{
				continue;
			}
			bool mandragora = context.Profile.MandragoraOrder(battleNpc.NameId) >= 0;
			bool targetless = battleNpc.TargetObjectId == 0;
			IPlayerCharacter victim = null;
			if (targetless)
			{
				if (mandragora || (battleNpc.StatusFlags & StatusFlags.InCombat) == 0)
				{
					continue;
				}
			}
			else
			{
				if (!(ECommons.DalamudServices.Svc.Objects.SearchById(battleNpc.TargetObjectId) is IPlayerCharacter victimObject) || victimObject.IsDead || victimObject.GameObjectId == localPlayer.GameObjectId || IsTankClassJob(victimObject.ClassJob.RowId))
				{
					continue;
				}
				victim = victimObject;
			}
			int rank = (targetless ? 1 : 0) + (mandragora ? 2 : 0);
			float priorityDistance = distanceSquared - ((battleNpc.GameObjectId == currentTargetId) ? 9f : 0f);
			if (rank < bestRank || (rank == bestRank && priorityDistance < closest))
			{
				bestRank = rank;
				closest = priorityDistance;
				threat = battleNpc;
				threatened = victim;
			}
		}
		if (threat == null)
		{
			return false;
		}
		TryTankProvoke(threat, threatened, scope);
		if (ECommons.DalamudServices.Svc.Targets.Target?.GameObjectId != threat.GameObjectId)
		{
			string threatState = ((threatened != null) ? $"is attacking {threatened.Name}" : "does not have a target yet");
			Diag($"{scope}: {threat.Name} ({threat.GameObjectId:X}) {threatState}; the tank target moves to it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			ECommons.DalamudServices.Svc.Targets.Target = threat;
		}
		return true;
	}

	private unsafe static void TryTankProvoke(IBattleNpc threat, IPlayerCharacter? threatened, string scope)
	{
		if (threatened == null)
		{
			return;
		}
		ActionManager* actionManager = ActionManager.Instance();
		if (actionManager == null || actionManager->GetActionStatus(ActionType.Action, 7533u, threat.GameObjectId, checkRecastActive: true, checkCastingActive: true, null) != 0)
		{
			return;
		}
		if (actionManager->UseAction(ActionType.Action, 7533u, threat.GameObjectId, 0u, ActionManager.UseActionMode.None, 0u, null))
		{
			RunLog.Info($"{scope}: {threat.Name} ({threat.GameObjectId:X}) is attacking {threatened.Name}; used Provoke.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
	}

	private static bool IsTankClassJob(uint classJobId)
	{
		return classJobId == 1 || classJobId == 3 || classJobId == 19 || classJobId == 21 || classJobId == 32 || classJobId == 37;
	}

	private bool FocusPriorityEnemy(DungeonContext context, string scope, IBattleNpc? enemy)
	{
		Configuration config = context.Config;
		IBattleNpc battleNpc = DungeonField.PriorityEnemy(context.Profile, config.PreferBonusFor(context.Profile.Key), config.DungeonMandragorasInOrder);
		IBattleNpc battleNpc2 = (config.DungeonMandragorasInOrder ? null : DungeonField.NearestNonMandragora(context.Profile));
		bool flag = !config.DungeonMandragorasInOrder && (DungeonField.UnpulledMandragora(context.Profile) || (battleNpc2 != null && DungeonField.AnyMandragora(context.Profile)));
		SetPriorityTargeting(scope, (battleNpc != null) | flag, flag);
		if (battleNpc != null)
		{
			if (ECommons.DalamudServices.Svc.Targets.Target?.GameObjectId != battleNpc.GameObjectId)
			{
				Diag($"{scope}: targeting {battleNpc.Name} ({battleNpc.GameObjectId:X}, name id {battleNpc.NameId}) first.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				ECommons.DalamudServices.Svc.Targets.Target = battleNpc;
			}
			return true;
		}
		if (!flag)
		{
			return false;
		}
		IBattleNpc battleNpc3 = battleNpc2 ?? enemy;
		if (ECommons.DalamudServices.Svc.Targets.Target is IBattleNpc battleNpc4 && (DungeonField.Unpulled(context.Profile, battleNpc4) || (battleNpc2 != null && context.Profile.MandragoraOrder(battleNpc4.NameId) >= 0)))
		{
			Diag($"{scope}: {battleNpc4.Name} ({battleNpc4.GameObjectId:X}) is a mandragora the settings leave for last; {((battleNpc3 == null) ? "dropping the target" : $"targeting {battleNpc3.Name} ({battleNpc3.GameObjectId:X}) instead")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			ECommons.DalamudServices.Svc.Targets.Target = battleNpc3;
		}
		else if (battleNpc3 != null && !LiveEnemy(ECommons.DalamudServices.Svc.Targets.Target))
		{
			IGameObject target = ECommons.DalamudServices.Svc.Targets.Target;
			Diag($"{scope}: targeting {battleNpc3.Name} ({battleNpc3.GameObjectId:X}){((target == null) ? string.Empty : $" instead of {target.Name} ({target.GameObjectId:X})")}; the mandragoras are left for last.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			ECommons.DalamudServices.Svc.Targets.Target = battleNpc3;
		}
		return true;
	}

	private static bool LiveEnemy(IGameObject? target)
	{
		if (target is IBattleNpc a && !target.IsDead)
		{
			return a.IsHostile();
		}
		return false;
	}

	private void SetPriorityTargeting(string scope, bool manual, bool autoTargetPaused)
	{
		if (manual != priorityTargeting)
		{
			priorityTargeting = manual;
			string[] targetingModules = TreasureCombatPreset.TargetingModules;
			bool modernMovementOnly = BossModIPC.Instance.UsesModernMovementOnlyPreset();
			int num = 0;
			if (!modernMovementOnly)
			{
				for (int i = 0; i < targetingModules.Length; i++)
				{
					if (manual ? BossModIPC.Instance.AddTransientStrategy("Auto Treasure Maps", targetingModules[i], "Targeting", "Manual") : BossModIPC.Instance.ClearTransientStrategy("Auto Treasure Maps", targetingModules[i], "Targeting"))
					{
						num++;
					}
				}
			}
			Diag(manual ? (modernMovementOnly ? $"{scope}: the modern combat provider follows the chosen game target for now." : $"{scope}: the rotations attack only the chosen target for now ({num} of {targetingModules.Length} took it).") : (scope + ": no enemy is wanted first any more; the rotations pick their targets again."), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		if (autoTargetPaused != this.autoTargetPaused)
		{
			this.autoTargetPaused = autoTargetPaused;
			bool value = (autoTargetPaused ? BossModIPC.Instance.AddTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.MiscAI.AutoTarget", "General", "Passive") : BossModIPC.Instance.ClearTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.MiscAI.AutoTarget", "General"));
			Diag(autoTargetPaused ? $"{scope}: a mandragora is in the room; the combat plugin's automatic targeting rests (took it: {value})." : (scope + ": the combat plugin's automatic targeting is back."), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
	}

	private void ReleasePriorityTargeting(string scope)
	{
		SetPriorityTargeting(scope, manual: false, autoTargetPaused: false);
	}

	private bool LureOngoing(DungeonInProgress dungeon)
	{
		if (LureDialog.Open() || DungeonField.LureGuessPending())
		{
			return true;
		}
		bool flag = Messages.TryGetLatest(LureMessages, dungeon.RoundStartedAtMs, out var message);
		if (flag)
		{
			uint id = message.Id;
			bool flag2 = ((id - 6965 <= 2 || id == 6969) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return Environment.TickCount64 - message.AtMs < 360000;
		}
		return false;
	}

	private async Task AnswerDungeonLure(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		LurePolicy policy = Plugin.Instance.Configuration.DungeonLurePolicy;
		if (DungeonField.LureGuessPending() && !LureDialog.Open())
		{
			await AwaitLureGuess("dungeon-lure", context, policy);
			return;
		}
		if (policy != LurePolicy.AskMe && !LureDialog.Open())
		{
			Status = "Gambler's Lure: waiting for it to end";
			await NextFrame(10);
			return;
		}
		bool flag = policy == LurePolicy.Auto;
		if (flag)
		{
			flag = await PlayLure("dungeon-lure", dungeon);
		}
		if (flag)
		{
			return;
		}
		flag = policy == LurePolicy.OpenCoffer;
		if (flag)
		{
			flag = await AnswerLureWindow("dungeon-lure", challenge: false);
		}
		if (!flag)
		{
			if (!dungeon.LureNoticeShown)
			{
				dungeon.LureNoticeShown = true;
				Diag("dungeon-lure: the Gambler's Lure is up; it is left to the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatLure));
			}
			Status = "Gambler's Lure: up to you";
			while (LureOngoing(dungeon) && !CancelToken.IsCancellationRequested && context.InDungeon)
			{
				await NextFrame(10);
			}
		}
	}

	private async Task<bool> PlayLure(string scope, DungeonInProgress dungeon)
	{
		if (!LureDialog.TryReadRareLoot(out List<uint> rare, out int entries))
		{
			Warn(scope + ": the lure window's treasure could not be read; taking the treasure as it is.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			return await AnswerLureWindow(scope, challenge: false);
		}
		rare.RemoveAll((uint itemId) => !LootCleanup.KeepsRare(itemId));
		int next = NextLureChallenge(dungeon);
		int? num = null;
		int raw = 0;
		if (next > 1)
		{
			num = DungeonField.LureCardFace(left: false, out raw);
		}
		bool challenge = !lureUnattended && WorthChallenging(next, num, rare.Count > 0);
		string text = string.Join(", ", rare.Select((uint itemId) => NotableLoot.Name(itemId)));
		string value = ((next == 1) ? "none yet" : (num?.ToString(CultureInfo.InvariantCulture) ?? $"unreadable (mask 0x{raw:X})"));
		Diag($"{scope}: {entries} treasure entr(ies), rare loot kept [{text}], unattended {lureUnattended}; challenge {next}, next card {value}: {(challenge ? "challenging" : "taking the treasure")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		if (rare.Count > 0 && !dungeon.LureNoticeShown)
		{
			dungeon.LureNoticeShown = true;
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatLureRare, text));
		}
		if (!(await AnswerLureWindow(scope, challenge)))
		{
			return false;
		}
		ECommons.DalamudServices.Svc.Chat.Print(challenge ? ("[ATM] " + Loc.T(L.Dungeon.ChatLureChallenge, next)) : ("[ATM] " + Loc.T(L.Dungeon.ChatLureTake, next)));
		return true;
	}

	private static bool WorthChallenging(int next, int? card, bool rare)
	{
		if (next == 1)
		{
			return !rare;
		}
		if (next <= 5 && card.HasValue)
		{
			int valueOrDefault = card.GetValueOrDefault();
			int num = Math.Max(9 - valueOrDefault, valueOrDefault - 1);
			if (rare)
			{
				return num >= 6;
			}
			return next switch
			{
				2 => valueOrDefault != 5, 
				3 => num >= 6, 
				_ => num >= 7, 
			};
		}
		return false;
	}

	private async Task AwaitLureGuess(string scope, DungeonContext context, LurePolicy policy)
	{
		Status = "Gambler's Lure: waiting for the guess";
		long dealtAt = Environment.TickCount64;
		var (shown, value) = await WaitForShownCard(context);
		Diag($"{scope}: the card dealt face up reads {shown?.ToString(CultureInfo.InvariantCulture) ?? "unreadable"} (mask 0x{value:X}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		if (shown.HasValue)
		{
			int valueOrDefault = shown.GetValueOrDefault();
			bool flag = valueOrDefault < 5 || (valueOrDefault == 5 && Random.Shared.Next(2) == 0);
			if (policy == LurePolicy.Auto)
			{
				await GuessLure(scope, context, flag, $"the card shows {valueOrDefault}");
				return;
			}
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatLureCardHint, valueOrDefault, Loc.T(flag ? L.Dungeon.LureHigh : L.Dungeon.LureLow)));
		}
		while (DungeonField.LureGuessPending() && !CancelToken.IsCancellationRequested && context.InDungeon)
		{
			if (!shown.HasValue && policy == LurePolicy.Auto && Environment.TickCount64 - dealtAt >= 60000 && !NpcInteraction.SelectYesnoOpen())
			{
				lureUnattended = true;
				bool flag2 = Random.Shared.Next(2) == 0;
				Warn($"{scope}: no guess within {60}s and the card unreadable; guessing at random and taking the coffers as they are for the rest of the run.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatLureBlindGuess, Loc.T(flag2 ? L.Dungeon.LureHigh : L.Dungeon.LureLow)));
				await GuessLure(scope, context, flag2, "a coin toss");
				return;
			}
			await NextFrame(10);
		}
		if (!CancelToken.IsCancellationRequested && lureUnattended && Environment.TickCount64 - dealtAt < 60000)
		{
			lureUnattended = false;
			Diag(scope + ": the player guessed; challenges are back on.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
	}

	private async Task<(int? Card, int Raw)> WaitForShownCard(DungeonContext context)
	{
		long deadline = Environment.TickCount64 + 3000;
		while (Environment.TickCount64 < deadline && DungeonField.LureGuessPending() && !CancelToken.IsCancellationRequested && context.InDungeon)
		{
			int? num = DungeonField.LureShownCard(out var raw);
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				return (Card: valueOrDefault, Raw: raw);
			}
			await NextFrame(10);
		}
		return (Card: null, Raw: 0);
	}

	private async Task GuessLure(string scope, DungeonContext context, bool high, string reason)
	{
		if (!(await HumanDelay(HumanAction.OpenCoffer, scope)))
		{
			return;
		}
		IGameObject gameObject = DungeonField.LureChoice(high);
		if (gameObject != null)
		{
			ulong choiceId = gameObject.GameObjectId;
			string text = (high ? "high" : "low");
			Diag($"{scope}: guessing {text} ({reason}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			Status = "Gambler's Lure: guessing";
			bool promptBefore = context.PromptOpen();
			bool interacted = await context.Interact(() => ECommons.DalamudServices.Svc.Objects.SearchById(choiceId), "lure choice " + text, NpcInteraction.SelectYesnoOpen, scope);
			if (await WaitUntilTimed(NpcInteraction.SelectYesnoOpen, 10000, "lure guess question"))
			{
				context.ConfirmPrompt(scope, interacted || NpcInteraction.SelectYesnoOpen(), promptBefore);
			}
			await WaitUntilTimed(() => !DungeonField.LureGuessPending(), 10000, "lure guess taken");
		}
	}

	private int NextLureChallenge(DungeonInProgress dungeon)
	{
		long sinceMs = (Messages.TryGetLatest(6967u, dungeon.RoundStartedAtMs, out var message) ? message.AtMs : dungeon.RoundStartedAtMs);
		if (!Messages.TryGetLatest(6966u, sinceMs, out var message2) || !message2.TryGetParameter(0, out var value))
		{
			return 1;
		}
		return value + 1;
	}

	private async Task<bool> AnswerLureWindow(string scope, bool challenge)
	{
		Status = (challenge ? "Gambler's Lure: challenging" : "Opening the coffer as it is");
		if (!(await HumanDelay(HumanAction.OpenCoffer, scope)))
		{
			return true;
		}
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			if (!LureDialog.Open())
			{
				break;
			}
			if (challenge ? LureDialog.Challenge() : LureDialog.OpenCoffer())
			{
				Diag($"{scope}: {(challenge ? "challenging the lure" : "opening the coffer as it is")} (attempt {attempt}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			}
			await WaitUntilTimed(() => !LureDialog.Open(), 3000, "lure closed", 1);
		}
		if (!LureDialog.Open())
		{
			return true;
		}
		Warn(scope + ": the lure window would not take the choice; leaving it to the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		return false;
	}

	private async Task SettleDungeonLoot(DungeonContext context)
	{
		EnterStep(TreasurePhase.Looting);
		Status = "Looting";
		LootRoll choice = CurrentLootRoll();
		Func<uint, bool> any = (uint _) => true;
		int rounds = 0;
		long nextRollAt = 0L;
		long deadline = Environment.TickCount64 + 15000;
		while (!CancelToken.IsCancellationRequested && Environment.TickCount64 < deadline && LootRolls.Pending(any) > 0)
		{
			long tickCount = Environment.TickCount64;
			if (choice != LootRoll.Manual && rounds < 2 && tickCount >= nextRollAt)
			{
				int value = LootRolls.Roll(choice, any);
				Diag($"Dungeon loot: rolled {choice} on {value} item(s); {LootRolls.Describe()}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				rounds++;
				nextRollAt = tickCount + 3000;
			}
			else if (rounds >= 2 && tickCount >= nextRollAt)
			{
				break;
			}
			await NextFrame(10);
		}
		await DelayMs(2000);
		if (LootRolls.Pending(any) > 0)
		{
			Diag($"Dungeon loot: {LootRolls.Pending(any)} item(s) still wait on a roll; trying again in {20}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			context.Dungeon.LootNotBeforeMs = Environment.TickCount64 + 20000;
		}
	}

	private async Task<bool> LeaveDungeonDuty(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		EnterStep(TreasurePhase.Finishing);
		Status = "Leaving the dungeon";
		if (LootRolls.Pending((uint _) => true) > 0)
		{
			Diag($"{"dungeon-leave"}: items still wait on a roll; waiting up to {60}s before leaving.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			await WaitUntilTimed(() => LootRolls.Pending((uint _) => true) == 0, 60000, "loot rolled before leaving");
			if (LootRolls.Pending((uint _) => true) > 0)
			{
				Warn($"{"dungeon-leave"}: {LootRolls.Pending((uint _) => true)} item(s) still wait on a roll; the dungeon is left to you so they are not lost.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatLootWaiting));
				return false;
			}
		}
		if (!(await HumanDelay(HumanAction.MoveOff, "dungeon-leave")))
		{
			return false;
		}
		IGameObject gameObject = DungeonField.NearestExit(dungeon.Profile);
		if (gameObject != null)
		{
			ulong exitId = gameObject.GameObjectId;
			Diag($"{"dungeon-leave"}: round {dungeon.Round} of {dungeon.Profile.Rounds} done and the field is quiet; leaving through the exit {gameObject.BaseId}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			dungeon.LeaveRequested = true;
			bool promptBefore = context.PromptOpen();
			bool interacted = await context.Interact(() => ECommons.DalamudServices.Svc.Objects.SearchById(exitId), $"exit {exitId:X}", () => NpcInteraction.SelectYesnoOpen() || context.Zoning, "dungeon-leave");
			context.ConfirmPrompt("dungeon-leave", interacted, promptBefore);
			if (await WaitUntilTimed(() => context.Zoning || !context.InDungeon, 15000, "leaving through the exit"))
			{
				return true;
			}
			Diag("dungeon-leave: the exit did not take the character out.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		}
		if (CanLeaveContent())
		{
			Diag($"{"dungeon-leave"}: round {dungeon.Round} of {dungeon.Profile.Rounds} done and the field is quiet; leaving the duty.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
			dungeon.LeaveRequested = true;
			LeaveContent();
			return await WaitUntilTimed(() => context.Zoning || !context.InDungeon, 15000, "leaving the duty");
		}
		Warn("dungeon-leave: the game does not let the duty be left yet and no exit is known.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Dungeon.cs");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatStuck));
		return false;
	}

	private protected static bool CanLeaveContent()
	{
		return EventFramework.CanLeaveCurrentContent();
	}

	private protected static void LeaveContent()
	{
		EventFramework.LeaveCurrentContent();
	}

	private string DescribeDungeonEnemyScan(DungeonContext context)
	{
		DungeonProfile profile = context.Profile;
		Vector3 playerPosition = DungeonField.PlayerPosition;
		int combatants = 0;
		int targetable = 0;
		int hostile = 0;
		int within45 = 0;
		int unpulledMandragoras = 0;
		List<(IBattleNpc Npc, float Distance)> nearby = new List<(IBattleNpc, float)>();
		IObjectTable objects = ECommons.DalamudServices.Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			if (!(objects[i] is IBattleNpc battleNpc))
			{
				continue;
			}
			if (battleNpc.BattleNpcKind == BattleNpcSubKind.Combatant)
			{
				combatants++;
			}
			float distance = Vector3.Distance(playerPosition, battleNpc.Position);
			bool isTargetable = battleNpc.IsTargetable;
			bool isAlive = !battleNpc.IsDead && battleNpc.CurrentHp != 0;
			bool isHostile = battleNpc.IsHostile();
			if (isTargetable)
			{
				targetable++;
			}
			if (isHostile)
			{
				hostile++;
			}
			if (distance <= 45f)
			{
				within45++;
			}
			int mandragoraOrder = profile.MandragoraOrder(battleNpc.NameId);
			bool unpulled = DungeonField.Unpulled(profile, battleNpc);
			if (mandragoraOrder >= 0 && unpulled && isTargetable && isAlive)
			{
				unpulledMandragoras++;
			}
			if (distance <= 60f)
			{
				nearby.Add((battleNpc, distance));
			}
		}
		IBattleNpc nearest = context.NearestEnemy(out var accepted);
		nearby.Sort((left, right) => left.Distance.CompareTo(right.Distance));
		StringBuilder candidates = new StringBuilder();
		int shown = 0;
		foreach ((IBattleNpc npc, float distance) in nearby)
		{
			if (shown++ >= 5)
			{
				break;
			}
			if (candidates.Length > 0)
			{
				candidates.Append("; ");
			}
			int mandragoraOrder = profile.MandragoraOrder(npc.NameId);
			bool inNpcCombat = (npc.StatusFlags & StatusFlags.InCombat) != 0;
			candidates.Append($"{npc.Name}({npc.NameId}) {npc.GameObjectId:X} d{distance:F1} hp{npc.CurrentHp}/{npc.MaxHp} kind{npc.BattleNpcKind} tgt{npc.IsTargetable} host{npc.IsHostile()} dead{npc.IsDead} npcCombat{inNpcCombat} mand{mandragoraOrder} unpulled{DungeonField.Unpulled(profile, npc)}");
		}
		string nearestText = ((nearest == null) ? "none" : $"{nearest.Name}({nearest.NameId}) {nearest.GameObjectId:X}");
		return $"round {context.Dungeon.Round}, inCombat {ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat]}, accepted {accepted}, nearest {nearestText}, combatants {combatants}, targetable {targetable}, hostile {hostile}, within45 {within45}, unpulledMandragoras {unpulledMandragoras}; {(shown == 0 ? "no combatants within 60m" : candidates.ToString())}";
	}

	private static string DescribeField(DungeonContext context)
	{
		DungeonInProgress dungeon = context.Dungeon;
		IGameObject gameObject = DungeonField.NearestCoffer(dungeon, int.MaxValue);
		int count = DungeonField.AdvanceObjects(dungeon.Profile).Count;
		context.NearestEnemy(out var count2);
		Vector3 playerPosition = DungeonField.PlayerPosition;
		return $"at ({playerPosition.X:F1}, {playerPosition.Y:F1}, {playerPosition.Z:F1}), coffer {((gameObject == null) ? "none" : $"{gameObject.BaseId} ({dungeon.CofferInteractions(gameObject.GameObjectId)} interaction(s))")}, {count} advance object(s), {count2} enemy(ies), in combat {ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat]}, loot waiting {LootRolls.Pending((uint _) => true)}";
	}

	private static void AnnounceDungeon(in DungeonResult result)
	{
		string text = TerritoryNames.Of(result.Profile.TerritoryId);
		string text2 = Loc.T(DungeonOutcomes.Label(result.Outcome));
		string text3 = result.Gil.ToString("N0", Loc.Culture);
		string text4 = Loc.T(L.Dungeon.ChatEnded, text, text2, result.Round, text3, result.ItemCount);
		DungeonOutcome outcome = result.Outcome;
		if (outcome <= DungeonOutcome.Expelled)
		{
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + text4);
		}
		else
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + text4);
		}
	}

	private protected async Task FightOffAttackers(string scope, int capMs = 45000)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] || IsKnockedOut())
		{
			return;
		}
		if (MapGatherTable.IsGathererClassJob(GearsetSwitcher.CurrentClassJobId()))
		{
			Diag(scope + ": in combat on a gatherer (" + ConditionTag() + "); not fighting", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			return;
		}
		EnsureCombatPreset();
		Status = "Fighting off what is still attacking";
		Diag(scope + ": still in combat (" + ConditionTag() + "); fighting off whatever is attacking", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
		long deadline = Environment.TickCount64 + capMs;
		ReleaseCombatMovement(scope);
		try
		{
			while (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && Environment.TickCount64 < deadline)
			{
				if (CancelToken.IsCancellationRequested || IsKnockedOut())
				{
					return;
				}
				await KeepPresetFighting(scope);
				IGameObject target = ECommons.DalamudServices.Svc.Targets.Target;
				if (target != null && (target.IsDead || !EnmityList.Contains(target.EntityId)))
				{
					ECommons.DalamudServices.Svc.Targets.Target = null;
				}
				await NextFrame(15);
			}
		}
		finally
		{
			BossModIPC.Instance.ClearActive();
			HoldCombatMovement(scope);
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			Diag($"{scope}: still in combat after {capMs / 1000}s of fighting; carrying on", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
		}
	}

	private protected async Task KeepPresetFighting(string scope)
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			BossModIPC.Instance.ClearActive();
			await SafeDismount(scope + "-aggro-dismount");
		}
		AssertCombatPresetActive();
	}

	private protected void EnsureCombatPreset()
	{
		if (combatPresetEnsured)
		{
			return;
		}
		Configuration configuration = Plugin.Instance.Configuration;
		int loadedBossModEditions = 0;
		foreach (IExposedPlugin installedPlugin in ECommons.DalamudServices.Svc.PluginInterface.InstalledPlugins)
		{
			if (installedPlugin.IsLoaded && (installedPlugin.InternalName == "BossMod" || installedPlugin.InternalName == "BossModReborn"))
			{
				loadedBossModEditions++;
			}
		}
		if (loadedBossModEditions > 1)
		{
			Warn("Fight: BossMod and BossModReborn are both loaded; they register the same BossMod IPC names, so the combat preset may be created in either edition. Disable one of them if combat behaves inconsistently.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
		}
		bool flag = BossModIPC.Instance.GetPreset("Auto Treasure Maps") == null;
		bool flag2 = configuration.BundledCombatPresetRevision < TreasureCombatPreset.Revision;
		if (!flag && !flag2)
		{
			combatPresetEnsured = true;
			return;
		}
		Diag(flag ? "Fight: creating the 'Auto Treasure Maps' combat preset" : $"Fight: the '{"Auto Treasure Maps"}' preset is at revision {configuration.BundledCombatPresetRevision}, the bundled one is {TreasureCombatPreset.Revision}; overwriting it", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
		if (!BossModIPC.Instance.CreatePreset(TreasureCombatPreset.GetSerialized(), overwrite: true))
		{
			Warn("Fight: the combat plugin refused the 'Auto Treasure Maps' preset; the next fight tries again", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			return;
		}
		string? storedPreset = BossModIPC.Instance.GetPreset("Auto Treasure Maps");
		if (!TreasureCombatPreset.HasModernMovementCore(storedPreset))
		{
			Warn("Fight: the combat plugin accepted the 'Auto Treasure Maps' preset but kept neither targeting nor movement; it is incompatible with this plugin's combat automation", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			return;
		}
		if (!TreasureCombatPreset.HasLegacyRotationModules(storedPreset))
		{
			if (BossModIPC.Instance.CreatePreset(TreasureCombatPreset.GetSerializedModern(), overwrite: true))
			{
				Diag("Fight: the combat plugin uses the modern movement-only autorotation architecture; rewrote 'Auto Treasure Maps' without legacy rotation modules", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			}
			else
			{
				Diag("Fight: the combat plugin uses the modern movement-only autorotation architecture; keeping the compatibility form of 'Auto Treasure Maps'", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			}
		}
		else
		{
			Diag("Fight: the combat plugin kept the legacy rotation modules in 'Auto Treasure Maps'", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
		}
		configuration.BundledCombatPresetRevision = TreasureCombatPreset.Revision;
		configuration.Save();
		combatPresetEnsured = true;
	}

	private protected void AssertCombatPresetActive()
	{
		BossModIPC instance = BossModIPC.Instance;
		if (!(instance.GetActive() == "Auto Treasure Maps"))
		{
			if (instance.SetActive("Auto Treasure Maps"))
			{
				combatPresetRefusalLogged = false;
			}
			else if (!combatPresetRefusalLogged)
			{
				combatPresetRefusalLogged = true;
				Warn("Fight: the combat plugin would not activate the 'Auto Treasure Maps' preset", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			}
		}
	}

	private async Task BounceCombatPreset()
	{
		BossModIPC.Instance.ClearActive();
		await NextFrame(2);
		AssertCombatPresetActive();
	}

	private static bool ParkCombatPresetMovement()
	{
		BossModIPC instance = BossModIPC.Instance;
		if (instance.CanClearTransientStrategy && instance.AddTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.MiscAI.NormalMovement", "Destination", "None"))
		{
			return true;
		}
		instance.ClearActive();
		return false;
	}

	private void ResumeCombatPresetMovement()
	{
		if (!BossModIPC.Instance.ClearTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.MiscAI.NormalMovement", "Destination"))
		{
			Diag("Fight: could not lift the movement override; re-applying the preset instead", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Fight.cs");
			BossModIPC.Instance.ClearActive();
		}
	}

	private protected async Task<bool> ReturnFromGatherer()
	{
		if (GatherGearsetReturn.Settling)
		{
			await WaitUntilTimed(() => !GatherGearsetReturn.Settling, 10000, "gather-return-settle", 1);
		}
		if (!GatherGearsetReturn.TryGetOwed(out var owed))
		{
			return true;
		}
		Diag("Gather: the character is still on " + GearsetSwitcher.ClassJobLabel(GearsetSwitcher.CurrentClassJobId()) + " from an earlier gather; switching back first", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		return await SwitchBack(owed, "gather-return");
	}

	private protected async Task<GatherAnswer> GatherDailyMap(DailyMapPlan plan, int maxVisits)
	{
		await FightOffAttackers("gather");
		if (CancelToken.IsCancellationRequested)
		{
			return GatherAnswer.Cancelled;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			return GatherAnswer.Failed(L.Gather.ReasonInCombat);
		}
		GearsetReturn memory = GatherGearsetReturn.Remember(plan.ClassJobId);
		try
		{
			GatherAnswer answer = await SwitchAndGather(plan, maxVisits, "gather");
			if (CancelToken.IsCancellationRequested)
			{
				return GatherAnswer.Cancelled with
				{
					MapItemId = answer.MapItemId
				};
			}
			if (await SwitchBack(memory, "gather-switch-back"))
			{
				return answer;
			}
			return CancelToken.IsCancellationRequested ? GatherAnswer.Cancelled with
			{
				MapItemId = answer.MapItemId
			} : GatherAnswer.Failed(L.Gather.ReasonSwitchBackFailed)with
			{
				MapItemId = answer.MapItemId
			};
		}
		finally
		{
			LetGoOfGearset();
		}
	}

	private protected async Task<AllowanceReading> RefreshAllowance(string reason)
	{
		MapAllowance.Request(reason);
		return (await WaitUntilTimed(() => !MapAllowance.ReplyPending, 5000, "allowance reply")) ? MapAllowance.Read() : default(AllowanceReading);
	}

	private static void LetGoOfGearset()
	{
		GatherGearsetReturn.Release();
		if (GatherGearsetReturn.TryGetOwed(out var owed))
		{
			GatherGearsetReturn.Ask(in owed, "gather cut short");
		}
	}

	private async Task<GatherAnswer> SwitchAndGather(DailyMapPlan plan, int maxVisits, string scope)
	{
		Status = "Switching to the gatherer";
		switch (await GearsetSwitcher.EquipFor(plan.ClassJobId, plan.GearsetIndex, CancelToken))
		{
		case GearsetSwitchResult.Cancelled:
			return GatherAnswer.Cancelled;
		case GearsetSwitchResult.InCombat:
			return GatherAnswer.Failed(L.Gather.ReasonInCombat);
		case GearsetSwitchResult.NoGearset:
			return GatherAnswer.Failed((plan.Gatherer == Gatherer.Miner) ? L.Gather.ReasonNoMinerGearset : L.Gather.ReasonNoBotanistGearset);
		case GearsetSwitchResult.Refused:
		case GearsetSwitchResult.TimedOut:
			return GatherAnswer.Failed(L.Gather.ReasonSwitchFailed);
		default:
			return await GatherInArea(plan, maxVisits, scope);
		}
	}

	private async Task<GatherAnswer> GatherInArea(DailyMapPlan plan, int maxVisits, string scope)
	{
		MapGatherArea area = plan.Area;
		Vector3 vector = NearestKnownNode(in area, area.Centre);
		gatherRetreat = AetherytePosition(in area) ?? vector;
		Diag($"Gather: base {area.BaseId} in {TerritoryNames.Of(area.TerritoryId)} for {plan.Group.MapItemIds.Length} map(s) of level {plan.Group.Level}, up to {maxVisits} node(s)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		if (UnderAttack())
		{
			return await LeaveAttackers(scope + "-start");
		}
		Status = "Travelling to the gathering area";
		bool flag = await TravelTo(area.TerritoryId, vector, 30f);
		if (UnderAttack())
		{
			return await LeaveAttackers(scope + "-travel");
		}
		if (!flag)
		{
			return CancelToken.IsCancellationRequested ? GatherAnswer.Cancelled : GatherAnswer.Failed(L.Gather.ReasonTravelFailed);
		}
		List<GatherNodeKey> standing = new List<GatherNodeKey>();
		bool[] searched = new bool[area.Nodes.Length];
		for (int visit = 1; visit <= maxVisits; visit++)
		{
			IGameObject gameObject = await FindGatherNode(area, standing, searched, scope);
			if (CancelToken.IsCancellationRequested)
			{
				return GatherAnswer.Cancelled;
			}
			if (UnderAttack())
			{
				return await LeaveAttackers(scope + "-search");
			}
			if (gameObject == null)
			{
				Diag($"Gather: no live node of base {area.BaseId} left to open after {visit - 1} visit(s)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
				return GatherAnswer.NoMap((visit == 1) ? L.Gather.ReasonNoNode : L.Gather.ReasonNoMap);
			}
			GatherAnswer result = await VisitNode(plan, gameObject, standing, $"{scope}-node#{visit}");
			if (result.Outcome != GatherOutcome.NoMap)
			{
				return result;
			}
			Array.Clear(searched);
		}
		Diag($"Gather: opened {maxVisits} node(s) without the map", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		return GatherAnswer.NoMap(L.Gather.ReasonNoMap);
	}

	private async Task<IGameObject?> FindGatherNode(MapGatherArea area, List<GatherNodeKey> standing, bool[] searched, string scope)
	{
		if (await WaitUntilTimed(() => GatherOps.FindLiveNode(in area, standing) != null, 3000, scope + "-look"))
		{
			return GatherOps.FindLiveNode(in area, standing);
		}
		ImmutableArray<Vector3> nodes = area.Nodes;
		while (!CancelToken.IsCancellationRequested && !UnderAttack())
		{
			int num = NextSearchSpot(nodes.AsSpan(), searched);
			if (num < 0)
			{
				return null;
			}
			MarkSearched(nodes.AsSpan(), searched, num);
			Status = "Looking for a gathering node";
			await TravelTo(area.TerritoryId, nodes[num], 15f);
			if (await WaitUntilTimed(() => GatherOps.FindLiveNode(in area, standing) != null, 3000, scope + "-look"))
			{
				return GatherOps.FindLiveNode(in area, standing);
			}
		}
		return null;
	}

	private async Task<GatherAnswer> VisitNode(DailyMapPlan plan, IGameObject node, List<GatherNodeKey> standing, string scope)
	{
		GatherNodeKey key = GatherOps.KeyOf(node);
		ulong objectId = node.GameObjectId;
		Status = "Heading to a gathering node";
		Diag($"{scope}: node {node.BaseId} at {FormatPosition(node.Position)}, {DistanceTo(node.Position):F0}m away", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		if (DistanceTo(node.Position) > 4f)
		{
			await TravelTo(plan.Area.TerritoryId, node.Position, 4f);
		}
		if (UnderAttack())
		{
			return await LeaveAttackers(scope);
		}
		if (CancelToken.IsCancellationRequested)
		{
			return GatherAnswer.Cancelled;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await LandAndDismount(key.Position, 2.5f, scope + "-land");
		}
		IGameObject target = await ApproachObject(() => GatherOps.FindById(objectId), "the gathering node", scope);
		bool flag = target == null;
		if (!flag)
		{
			flag = !(await ReadyToInteract(scope));
		}
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = !(await InteractWithObject(target, GatherOps.WindowOpen, scope));
		}
		if (flag2)
		{
			if (UnderAttack())
			{
				return await LeaveAttackers(scope);
			}
			if (CancelToken.IsCancellationRequested)
			{
				return GatherAnswer.Cancelled;
			}
			Diag(scope + ": could not open the node; leaving it", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
			standing.Add(key);
			return GatherAnswer.NoMap(L.Gather.ReasonNoMap);
		}
		await WaitUntilTimed(GatherOps.HasItems, 2000, scope + "-items", 3);
		return await WorkNode(plan, key, standing, scope);
	}

	private async Task<GatherAnswer> WorkNode(DailyMapPlan plan, GatherNodeKey key, List<GatherNodeKey> standing, string scope)
	{
		Plugin plugin = Plugin.Instance;
		ImmutableArray<uint> mapItemIds = plan.Group.MapItemIds;
		int refusedSlots = 0;
		bool reportedSibling = false;
		for (int gather = 0; gather < 12; gather++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				GatherOps.Close();
				return GatherAnswer.Cancelled;
			}
			if (UnderAttack())
			{
				return await LeaveAttackers(scope);
			}
			await WaitUntilTimed(() => GatherOps.WindowOpen() || !GatherOps.Gathering(), 3000, scope + "-window", 1);
			if (!GatherOps.WindowOpen())
			{
				Diag(scope + ": the node is gathered out without showing the map", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
				return GatherAnswer.NoMap(L.Gather.ReasonNoMap);
			}
			int num = GatherOps.FindSlot(mapItemIds, out var itemId);
			if (num != -1 && DailyMapPlanner.IsWanted(plugin, itemId))
			{
				return await GatherMap(num, itemId, scope);
			}
			if (num != -1 && !reportedSibling)
			{
				reportedSibling = true;
				Diag($"{scope}: the node shows map {itemId}, which is switched off or already in the bags; gathering the node out instead", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
			}
			int slot = GatherOps.PickFillerSlot(mapItemIds, refusedSlots, GatherOps.FreeBagSlots() > 1);
			if (slot == -1)
			{
				break;
			}
			Status = "Gathering out a node without the map";
			long since = TreasureMessageWatcher.Now;
			GatherOps.GatherSlot(slot);
			if (!(await WaitUntilTimed(() => GatherOps.ActionUnderWay() || !GatherOps.WindowOpen(), 2500, scope + "-gather-start", 1)))
			{
				if (Messages.ArrivedSince(1057u, since))
				{
					await CloseGatherWindow(scope);
					return GatherAnswer.Failed(L.Gather.ReasonBagsFull);
				}
				refusedSlots |= 1 << slot;
				Diag($"{scope}: slot {slot} would not gather; trying another", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
			}
			else
			{
				await WaitUntilTimed(() => !GatherOps.ActionUnderWay(), 8000, scope + "-gather-end", 1);
				await DelayMs(300);
			}
		}
		Diag(scope + ": nothing left that this gatherer can take from the node; leaving it standing", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		await CloseGatherWindow(scope);
		standing.Add(key);
		return GatherAnswer.NoMap(L.Gather.ReasonNoMap);
	}

	private async Task<GatherAnswer> GatherMap(int slot, uint mapItemId, string scope)
	{
		Status = "Gathering the map";
		GatherAnswer answer = GatherAnswer.Failed(L.Gather.ReasonNotConfirmed);
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			Diag($"{scope}: the node shows map {mapItemId} in slot {slot}; gathering it (try {attempt}/{3})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
			long now = TreasureMessageWatcher.Now;
			GatherOps.GatherSlot(slot);
			GatherAnswer? result = await WaitForGatherResult(mapItemId, now);
			if (CancelToken.IsCancellationRequested)
			{
				GatherOps.Close();
				return GatherAnswer.Cancelled;
			}
			await WaitUntilTimed(() => !GatherOps.ActionUnderWay(), 8000, scope + "-map-end", 1);
			if (result.HasValue)
			{
				GatherAnswer valueOrDefault = result.GetValueOrDefault();
				answer = valueOrDefault;
				break;
			}
			await WaitUntilTimed(() => GatherOps.WindowOpen() || !GatherOps.Gathering(), 3000, scope + "-map-window", 1);
			if (GatherOps.ItemAt(slot) != mapItemId)
			{
				break;
			}
		}
		Diag((answer.Outcome == GatherOutcome.Gathered) ? $"{scope}: map {mapItemId} gathered" : (scope + ": the map was not gathered (" + answer.Reason.Key + ")"), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		await CloseGatherWindow(scope);
		return answer;
	}

	private async Task<GatherAnswer?> WaitForGatherResult(uint mapItemId, long since)
	{
		long deadline = Environment.TickCount64 + 10000;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			GatherAnswer? gatherAnswer = GatherResultSince(mapItemId, since);
			if (gatherAnswer.HasValue)
			{
				return gatherAnswer.GetValueOrDefault();
			}
			await NextFrame(3);
		}
		return null;
	}

	private static GatherAnswer? GatherResultSince(uint mapItemId, long since)
	{
		if (Messages.TryGetLatest(1053u, since, out var message) && message.TryGetParameter(0, out var value) && value == (int)mapItemId)
		{
			return GatherAnswer.Gathered(mapItemId);
		}
		if (Plugin.Instance.Catalog.TryGetByTimewornItem(mapItemId, out var tier) && MapBag.TryFind(Plugin.Instance.Catalog, tier.Rank, out var _))
		{
			return GatherAnswer.Gathered(mapItemId);
		}
		if (Messages.ArrivedSince(3526u, since) || Messages.ArrivedSince(5544u, since))
		{
			return GatherAnswer.AllowanceUsed;
		}
		if (Messages.ArrivedSince(3524u, since))
		{
			return GatherAnswer.Failed(L.Gather.ReasonAlreadyCarrying);
		}
		if (Messages.ArrivedSince(5545u, since))
		{
			return GatherAnswer.Failed(L.Gather.ReasonRateZero);
		}
		if (!Messages.ArrivedSince(1057u, since))
		{
			return null;
		}
		return GatherAnswer.Failed(L.Gather.ReasonBagsFull);
	}

	private async Task CloseGatherWindow(string scope)
	{
		if (GatherOps.Gathering() || GatherOps.WindowOpen())
		{
			GatherOps.Close();
			if (!(await WaitUntilTimed(() => !GatherOps.Gathering(), 3000, scope + "-close", 1)))
			{
				GatherOps.Close();
			}
		}
	}

	private static bool UnderAttack()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			return IsKnockedOut();
		}
		return true;
	}

	private async Task<GatherAnswer> LeaveAttackers(string scope)
	{
		Warn(scope + ": attacked while on the gatherer (" + ConditionTag() + "); leaving instead of fighting", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		GatherOps.Close();
		await LeaveCombat(scope);
		return CancelToken.IsCancellationRequested ? GatherAnswer.Cancelled : GatherAnswer.Failed(L.Gather.ReasonAttacked);
	}

	private async Task LeaveCombat(string scope)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] || IsKnockedOut())
		{
			return;
		}
		Vector3? vector = gatherRetreat;
		if (!vector.HasValue)
		{
			return;
		}
		Vector3 retreat = vector.GetValueOrDefault();
		Status = "Leaving the area: under attack";
		MovementConfig movement;
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			movement = (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight] ? flightMovement : groundMountMovement);
		}
		else
		{
			movement = walkMovement;
		}
		MoveOp leave = new MoveOp((MoveOp move) => move.MoveInZone(retreat, movement.WithTolerance(5f), () => !ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat]));
		await RunCancellable(leave, 60000, scope + "-leave", IsKnockedOut);
		Exception fault = leave.Fault;
		if (fault != null)
		{
			Diag(scope + "-leave: faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			Warn($"{scope}-leave: still in combat after {60}s", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		}
	}

	private async Task<bool> SwitchBack(GearsetReturn memory, string scope)
	{
		if (GearsetSwitcher.CurrentClassJobId() == memory.ClassJobId)
		{
			GatherGearsetReturn.Done();
			return true;
		}
		Status = "Switching back to your gearset";
		await CloseGatherWindow(scope);
		await LeaveCombat(scope);
		GearsetSwitchResult gearsetSwitchResult = await GearsetSwitcher.EquipFor(memory.ClassJobId, memory.GearsetIndex, CancelToken);
		if (gearsetSwitchResult - 3 <= GearsetSwitchResult.NoGearset)
		{
			await DelayMs(3000);
			await LeaveCombat(scope);
			gearsetSwitchResult = await GearsetSwitcher.EquipFor(memory.ClassJobId, memory.GearsetIndex, CancelToken);
		}
		if (gearsetSwitchResult <= GearsetSwitchResult.Switched)
		{
			GatherGearsetReturn.Done();
			return true;
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn($"{scope}: could not switch back to {GearsetSwitcher.ClassJobLabel(memory.ClassJobId)} ({gearsetSwitchResult}, {ConditionTag()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Gather.cs");
		}
		return false;
	}

	private static Vector3 NearestKnownNode(in MapGatherArea area, Vector3 point)
	{
		ReadOnlySpan<Vector3> readOnlySpan = area.Nodes.AsSpan();
		Vector3 result = readOnlySpan[0];
		float num = float.MaxValue;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			float num2 = GroundDistance.SquaredBetween(point, readOnlySpan[i]);
			if (num2 < num)
			{
				num = num2;
				result = readOnlySpan[i];
			}
		}
		return result;
	}

	private static Vector3? AetherytePosition(in MapGatherArea area)
	{
		ReadOnlySpan<ZoneAetheryte> span = ZoneAetherytes.TeleportableIn(area.TerritoryId).Span;
		for (int i = 0; i < span.Length; i++)
		{
			if (span[i].Id == area.AetheryteId)
			{
				return span[i].Position;
			}
		}
		return null;
	}

	private static int NextSearchSpot(ReadOnlySpan<Vector3> nodes, bool[] searched)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return -1;
		}
		Vector3 position = localPlayer.Position;
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < nodes.Length; i++)
		{
			if (!searched[i])
			{
				float num2 = GroundDistance.SquaredBetween(position, nodes[i]);
				if (num2 < num)
				{
					num = num2;
					result = i;
				}
			}
		}
		return result;
	}

	private static void MarkSearched(ReadOnlySpan<Vector3> nodes, bool[] searched, int spot)
	{
		for (int i = 0; i < nodes.Length; i++)
		{
			if (GroundDistance.SquaredBetween(nodes[spot], nodes[i]) <= 1600f)
			{
				searched[i] = true;
			}
		}
	}

	private async Task<FightEnd> FightGuards(MapInProgress map)
	{
		EnterStep(TreasurePhase.Fighting);
		Status = "Fighting the coffer's guards";
		long openedAt = map.CofferOpenedAtMs;
		if (Messages.ArrivedSince(3765u, openedAt))
		{
			return FightEnd.Cleared;
		}
		if (map.Wave == 0)
		{
			await HumanDelay(HumanAction.Engage, "map-fight", EngageAtOnce);
		}
		long roundStartedAt = Environment.TickCount64;
		EnsureCombatPreset();
		ReleaseCombatMovement("map-fight");
		map.Wave = Math.Max(map.Wave, 1);
		long waveSeenAt = Math.Max(openedAt, map.WaveSeenAtMs);
		bool sawGuard = false;
		long quietSince = 0L;
		ulong lastPickedGuard = 0uL;
		try
		{
			while (true)
			{
				if (CancelToken.IsCancellationRequested)
				{
					return FightEnd.Cancelled;
				}
				ReadHuntClock();
				NotePortal(map);
				if (Messages.ArrivedSince(3752u, openedAt))
				{
					Diag($"{"map-fight"}: the game called time on the hunt in wave {map.Wave}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
					return FightEnd.TimedOut;
				}
				if (Messages.ArrivedSince(3765u, openedAt))
				{
					Diag($"{"map-fight"}: the game reports every guard defeated after {map.Wave} wave(s).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
					return FightEnd.Cleared;
				}
				if (IsKnockedOut())
				{
					if (!(await RecoverInHunt(map)))
					{
						return CancelToken.IsCancellationRequested ? FightEnd.Cancelled : FightEnd.Died;
					}
					EnterStep(TreasurePhase.Fighting);
					EnsureCombatPreset();
					ReleaseCombatMovement("map-fight");
					quietSince = 0L;
					continue;
				}
				long tickCount = Environment.TickCount64;
				if (Messages.TryGetLatest(3768u, waveSeenAt + 1, out var message))
				{
					waveSeenAt = (map.WaveSeenAtMs = message.AtMs);
					map.Wave++;
					quietSince = 0L;
					Diag($"{"map-fight"}: reinforcements, wave {map.Wave}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
				}
				GuardSurvey survey = TreasureGuards.Survey(map.CofferPosition, 50f);
				ShowFight(map.Wave, survey.Ours);
				if (survey.Ours > 0 && !sawGuard)
				{
					sawGuard = true;
					Diag($"{"map-fight"}: {survey.Ours} guard(s) of ours in sight ({survey.Others} other hunt guard(s) nearby).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
				}
				bool inCombat = ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat];
				if (sawGuard && survey.Ours == 0 && !inCombat)
				{
					if (quietSince == 0L)
					{
						quietSince = tickCount;
					}
					else if (tickCount - quietSince >= 3000)
					{
						Diag($"{"map-fight"}: no guard of ours alive and out of combat for {3}s after wave {map.Wave}; treating the field as cleared.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
						return FightEnd.Cleared;
					}
				}
				else
				{
					quietSince = 0L;
				}
				if (!sawGuard && !inCombat && tickCount - roundStartedAt >= 20000)
				{
					Diag($"{"map-fight"}: no guard of ours showed up within {20}s and nothing attacks ({survey.Others} other hunt guard(s) nearby); trying the lock.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
					return FightEnd.Cleared;
				}
				if (HuntOverdue(openedAt))
				{
					break;
				}
				await KeepPresetFighting("map-fight");
				lastPickedGuard = PickGuard(in survey, inCombat, lastPickedGuard, "map-fight");
				await NextFrame(15);
			}
			Warn($"{"map-fight"}: the hunt's time is up with no word from the game; giving up on wave {map.Wave}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
			return FightEnd.TimedOut;
		}
		finally
		{
			BossModIPC.Instance.ClearActive();
			HoldCombatMovement("map-fight");
		}
	}

	private static bool EngageAtOnce()
	{
		if (!IsKnockedOut())
		{
			if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
			{
				IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
				if (localPlayer != null && localPlayer.MaxHp != 0)
				{
					return (float)localPlayer.CurrentHp <= (float)localPlayer.MaxHp * 0.5f;
				}
			}
			return false;
		}
		return true;
	}

	private ulong PickGuard(in GuardSurvey survey, bool inCombat, ulong lastPicked, string scope)
	{
		IGameObject target = ECommons.DalamudServices.Svc.Targets.Target;
		if (target != null && (target.IsDead || (!EnmityList.Contains(target.EntityId) && !TreasureGuards.IsOurs(target))))
		{
			ECommons.DalamudServices.Svc.Targets.Target = null;
		}
		if (!inCombat && ECommons.DalamudServices.Svc.Targets.Target == null)
		{
			IBattleNpc nearest = survey.Nearest;
			if (nearest != null)
			{
				if (nearest.GameObjectId != lastPicked)
				{
					Diag($"{scope}: out of combat with a guard of ours alive; targeting {nearest.Name} ({nearest.GameObjectId:X}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
				}
				ECommons.DalamudServices.Svc.Targets.Target = nearest;
				return nearest.GameObjectId;
			}
		}
		return lastPicked;
	}

	private bool HuntOverdue(long openedAt)
	{
		long num = Environment.TickCount64 - openedAt;
		if (num > 600000)
		{
			return true;
		}
		long num2 = mapProgress?.HuntEndsAt ?? 0;
		if (num2 > 0 && num > 60000)
		{
			return TreasureHuntDirector.ServerNow() - num2 > 10;
		}
		return false;
	}

	private async Task<bool> RecoverInHunt(MapInProgress map)
	{
		Diag($"Fight: knocked out in wave {map.Wave}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
		if (!(await RecoverFromKnockout()) || CancelToken.IsCancellationRequested)
		{
			return false;
		}
		if (!HuntStillOn(map))
		{
			Diag("Fight: back on its feet, but the hunt is gone.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
			return false;
		}
		if (DistanceTo(map.CofferPosition) > 50f)
		{
			Diag($"Fight: back on its feet {DistanceTo(map.CofferPosition):F0}m from the coffer; heading back.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Guards.cs");
			await HoldCombatMovementAndSettle("map-rejoin");
			await TravelTo(map.Spot.TerritoryId, map.CofferPosition, 3f);
		}
		return !CancelToken.IsCancellationRequested && HuntStillOn(map);
	}

	protected async Task<bool> TakeCityBreak(uint cityTerritoryId, int durationMs)
	{
		string cityName = TerritoryNames.Of(cityTerritoryId);
		Diag($"Humanize: {durationMs / 1000}s break in {cityName} ({cityTerritoryId})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
		ECommons.DalamudServices.Svc.Chat.Print($"{"[ATM]"} Humanize: taking a ~{Math.Max(1, durationMs / 60000)}m break in {cityName}.");
		if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != cityTerritoryId)
		{
			bool reached = false;
			await RunWithStatusPinned("Teleporting to " + cityName, async () =>
			{
				reached = await TeleportToTerritory(cityTerritoryId, Vector3.Zero, "humanize-teleport", 60000);
			});
			if (!reached)
			{
				Diag($"Humanize: could not reach {cityName} (still in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}); no break taken", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
				return false;
			}
		}
		await WaitForNavmeshReady(60000);
		if (CancelToken.IsCancellationRequested)
		{
			return true;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await SafeDismount("humanize-dismount");
		}
		int value = await WanderUntil(cityTerritoryId, cityName, Environment.TickCount64 + durationMs);
		Diag($"Humanize: break in {cityName} over after {value} walk(s)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
		return true;
	}

	private async Task<int> WanderUntil(uint cityTerritoryId, string cityName, long deadline)
	{
		int walks = 0;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != cityTerritoryId)
			{
				Diag($"Humanize: now in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}, not {cityTerritoryId}; ending the break early", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
				break;
			}
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer == null)
			{
				await DelayMs(500);
				continue;
			}
			Vector3 from = localPlayer.Position;
			Vector3? vector = await PickWanderDestination(from);
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			if (vector.HasValue)
			{
				Vector3 spot = vector.GetValueOrDefault();
				int num = (int)Math.Min(90000L, deadline - Environment.TickCount64);
				if (num < 4000)
				{
					break;
				}
				walks++;
				Status = $"Wandering in {cityName} (~{(deadline - Environment.TickCount64) / 1000}s left)";
				Diag($"Humanize walk {walks}: {Vector3.Distance(from, spot):F0}m to {spot}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
				string label = $"humanize-walk#{walks}";
				MoveOp operation = new MoveOp((MoveOp moveOp) => moveOp.MoveInZone(spot, MovementConfig.Default.WithTolerance(4f), () => Environment.TickCount64 >= deadline));
				await RunCancellable(operation, num, label, StuckDetector.MoveStallAbort(label));
				if (CancelToken.IsCancellationRequested || Environment.TickCount64 >= deadline)
				{
					break;
				}
				await IdleUntil(RollWanderPauseMs(), deadline);
			}
			else
			{
				Status = "Idling in " + cityName;
				await IdleUntil(1500, deadline);
			}
		}
		return walks;
	}

	private async Task IdleUntil(int pauseMs, long deadline)
	{
		long val = Math.Max(0L, deadline - Environment.TickCount64);
		await DelayMs((int)Math.Min(pauseMs, val));
	}

	private async Task<Vector3?> PickWanderDestination(Vector3 from)
	{
		Configuration configuration = Plugin.Instance.Configuration;
		float shortest = Math.Max(1, configuration.HumanizerWanderMinMeters);
		float longest = Math.Max(shortest, configuration.HumanizerWanderMaxMeters);
		for (int attempt = 0; attempt < 8; attempt++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return null;
			}
			float x = Random.Shared.NextSingle() * ((float)Math.PI * 2f);
			float num = shortest + Random.Shared.NextSingle() * (longest - shortest);
			Vector3 position = new Vector3(from.X + MathF.Cos(x) * num, from.Y, from.Z + MathF.Sin(x) * num);
			Vector3? vector = NavmeshIPC.Instance.NearestPointReachable(position, 10f);
			if (!vector.HasValue)
			{
				continue;
			}
			Vector3 reachable = vector.GetValueOrDefault();
			if (!(Vector3.Distance(reachable, from) < shortest * 0.5f))
			{
				string text = RejectWanderRoute(await ProbeGroundRoute(from, reachable), Vector3.Distance(from, reachable));
				if (text == null)
				{
					return reachable;
				}
				Diag($"Humanize: candidate {reachable} rejected, {text}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Humanize.cs");
			}
		}
		return null;
	}

	private static string? RejectWanderRoute(in GroundRoute route, float straight)
	{
		return route.Kind switch
		{
			GroundRouteKind.Unknown => "no route", 
			GroundRouteKind.Partial => $"the route stops {route.ShortfallMeters:F1}m short (partial path)", 
			_ => (route.LengthMeters > straight * 2f) ? $"a {route.LengthMeters:F0}m detour for {straight:F0}m straight" : null, 
		};
	}

	private static int RollWanderPauseMs()
	{
		Configuration configuration = Plugin.Instance.Configuration;
		int num = Math.Max(0, configuration.HumanizerPauseMinSeconds);
		int num2 = Math.Max(num, configuration.HumanizerPauseMaxSeconds);
		return Random.Shared.Next(num, num2 + 1) * 1000;
	}

	private protected Task<IGameObject?> ApproachObject(uint baseId, string scope)
	{
		return ApproachObject(() => NpcInteraction.FindNearest(baseId), $"object {baseId}", scope);
	}

	private protected async Task<IGameObject?> ApproachObject(Func<IGameObject?> find, string name, string scope, bool raised = false)
	{
		if (!(await WaitUntilTimed(() => find() != null, 10000, scope + "-object")))
		{
			Diag(scope + ": " + name + " is not among the nearby objects", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
			return null;
		}
		IGameObject target = find();
		if (target == null)
		{
			return null;
		}
		if (WithinInteractRange(target, raised))
		{
			return target;
		}
		Vector3 targetPosition = target.Position;
		Vector3 standPoint = NavmeshIPC.Instance.NearestPointReachable(targetPosition) ?? targetPosition;
		string approachScope = scope + "-approach";
		Diag($"{approachScope}: {DistanceTo(targetPosition):F1}m from {name}, out of interact range; stepping to {FormatPosition(standPoint)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		MoveOp approach = new MoveOp((MoveOp move) => move.MoveInZone(standPoint, MovementConfig.InteractRange.WithTolerance(0.5f), () => WithinInteractRange(target, raised)));
		await RunCancellable(approach, 20000, approachScope, StuckDetector.MoveStallAbort(approachScope));
		Exception fault = approach.Fault;
		if (fault != null)
		{
			Diag(approachScope + ": faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		}
		if (!CancelToken.IsCancellationRequested && WithinInteractRange(target, raised))
		{
			return target;
		}
		Diag($"{approachScope}: still out of interact range, {DistanceTo(targetPosition):F1}m from {name}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		return null;
	}

	private static bool WithinInteractRange(IGameObject target, bool raised)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer != null)
		{
			bool num;
			if (!raised)
			{
				num = Vector3.DistanceSquared(localPlayer.Position, target.Position) <= 9f;
			}
			else
			{
				if (!(GroundDistance.Between(localPlayer.Position, target.Position) <= 3f))
				{
					goto IL_0078;
				}
				num = MathF.Abs(localPlayer.Position.Y - target.Position.Y) <= 5f;
			}
			if (num)
			{
				return target.IsInInteractRange();
			}
		}
		goto IL_0078;
		IL_0078:
		return false;
	}

	private protected async Task<bool> ReadyToInteract(string scope)
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			Diag(scope + ": dismounting to interact", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
			await SafeDismount(scope + "-dismount");
		}
		if (await WaitUntilTimed(NpcInteraction.PlayerReady, 10000, scope + "-ready", 2))
		{
			return true;
		}
		Diag(scope + ": cannot interact yet (" + NpcInteraction.DescribeBlockers() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		return false;
	}

	private protected async Task<bool> InteractWithObject(IGameObject target, Func<bool> doneWhen, string scope, bool raised = false)
	{
		NpcInteraction.Target(target);
		await WaitUntilTimed(() => NpcInteraction.IsTargeted(target), 1000, scope + "-target", 1);
		if (CancelToken.IsCancellationRequested || !WithinInteractRange(target, raised))
		{
			Diag($"{scope}: not interacting, {DistanceTo(target.Position):F1}m away; approach will be retried", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
			return false;
		}
		ulong num = NpcInteraction.Interact(target);
		if (num == 0L)
		{
			Diag(scope + ": the game rejected the interaction (" + NpcInteraction.DescribeBlockers() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
			return false;
		}
		Diag($"{scope}: interacted (result {num}); waiting for it to take effect", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		return await WaitForInteraction(doneWhen, scope);
	}

	private async Task<bool> WaitForInteraction(Func<bool> doneWhen, string scope)
	{
		long deadline = Environment.TickCount64 + 5000;
		bool sawMessage = false;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (doneWhen())
			{
				return true;
			}
			if (NpcInteraction.TalkOpen())
			{
				if (!sawMessage)
				{
					Diag(scope + ": a message is showing; moving past it", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
					sawMessage = true;
				}
				NpcInteraction.ProgressTalk();
			}
			await NextFrame(2);
		}
		Diag($"{scope}: the interaction did not take effect within {5}s ({NpcInteraction.DescribeBlockers()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Interact.cs");
		return false;
	}

	protected async Task<bool> SafeDismount(string scope)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			return true;
		}
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			return await GroundDismount(scope);
		}
		Vector3 around = ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;
		return await LandAndDismount(around, 0f, scope);
	}

	protected async Task<bool> LandAndDismount(Vector3 around, float standOffMeters, string scope)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			return true;
		}
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			return await GroundDismount(scope);
		}
		Status = "Landing";
		Vector3 vector = ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position ?? around;
		int num = FindLandingSpots(around, standOffMeters, vector, allowUnlandable: false, landingSpots);
		if (num == 0)
		{
			num = FindLandingSpots(around, standOffMeters, vector, allowUnlandable: true, landingSpots);
		}
		if (num == 0)
		{
			Diag(scope + ": no floor to land on around " + FormatPosition(around) + "; descending where the flight ended", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
			return await DescendAndDismount(scope);
		}
		int attempts = Math.Min(num, 3);
		for (int spotIndex = 0; spotIndex < attempts; spotIndex++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			Vector3 spot = landingSpots[spotIndex];
			string legScope = $"{scope}-land#{spotIndex + 1}";
			Diag($"{legScope}: flying {DistanceTo(spot):F0}m to a landable spot at {FormatPosition(spot)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
			MoveOp flight = new MoveOp((MoveOp move) => move.MoveInZone(spot, walkMovement.WithTolerance(1.5f), null));
			await RunCancellable(flight, 20000, legScope, StuckDetector.MoveStallAbort(legScope));
			Exception fault = flight.Fault;
			if (fault != null)
			{
				Diag(legScope + ": the landing flight faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
			}
			if (await DescendAndDismount(legScope))
			{
				return true;
			}
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			await BackOffInFlight(legScope);
		}
		Warn($"{scope}: could not land near {FormatPosition(around)} after {attempts} spot(s) ({ConditionTag()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
		return false;
	}

	private async Task<bool> DescendAndDismount(string scope)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			return true;
		}
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			return await GroundDismount(scope);
		}
		await DismountViaOp(scope, 6000, StuckDetector.AirborneFreezeAbort(scope));
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await SettleOnGround(scope);
			return true;
		}
		Diag(scope + ": the descent did not land (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
		CancelDescent();
		return false;
	}

	private async Task<bool> GroundDismount(string scope)
	{
		await DismountViaOp(scope, 8000);
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await SettleOnGround(scope);
			return true;
		}
		Diag(scope + ": still mounted after the dismount (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
		return false;
	}

	private async Task<bool> SettleOnGround(string scope)
	{
		long stableSince = 0L;
		float lastHeight = float.NaN;
		return await WaitUntilTimed(() =>
		{
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer == null || Airborne())
			{
				stableSince = 0L;
				lastHeight = float.NaN;
				return false;
			}
			long tickCount = Environment.TickCount64;
			float y = localPlayer.Position.Y;
			if (float.IsNaN(lastHeight) || MathF.Abs(y - lastHeight) > 0.05f)
			{
				lastHeight = y;
				stableSince = tickCount;
				return false;
			}
			return tickCount - stableSince >= 300;
		}, 5000, scope + "-settle", 2);
	}

	private static bool Airborne()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.MountOrOrnamentTransition] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Jumping])
		{
			return ECommons.DalamudServices.Svc.Condition[ConditionFlag.Jumping61];
		}
		return true;
	}

	private void CancelDescent()
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			UseGeneralAction(2u);
		}
	}

	private async Task BackOffInFlight(string scope)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer != null && ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			Vector3 position = localPlayer.Position;
			position.Y = localPlayer.Position.Y + 8f;
			Vector3 item = position;
			Diag($"{scope}: backing off {8f:F0}m upward", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Landing.cs");
			NavmeshIPC.Instance.MoveAlong(new List<Vector3>(1) { item }, fly: true);
			await DelayMs(1500);
			NavmeshIPC.Instance.Stop();
		}
	}

	private static int FindLandingSpots(Vector3 around, float standOffMeters, Vector3 from, bool allowUnlandable, Vector3[] spots)
	{
		NavmeshIPC instance = NavmeshIPC.Instance;
		bool flag = standOffMeters > 0f;
		int num = 0;
		Vector3? vector;
		if (!flag)
		{
			vector = LandingFloor(instance, around, allowUnlandable);
			if (vector.HasValue)
			{
				Vector3 valueOrDefault = vector.GetValueOrDefault();
				spots[num++] = valueOrDefault;
			}
		}
		float num2 = (flag ? standOffMeters : 6f);
		for (int i = 0; i < 6; i++)
		{
			float x = (float)Math.PI * 2f * (float)i / 6f;
			Vector3 point = around + new Vector3(MathF.Cos(x) * num2, 0f, MathF.Sin(x) * num2);
			vector = LandingFloor(instance, point, allowUnlandable);
			if (vector.HasValue)
			{
				Vector3 valueOrDefault2 = vector.GetValueOrDefault();
				spots[num++] = valueOrDefault2;
			}
		}
		if (!flag)
		{
			return num;
		}
		SortNearestFirst(spots, num, from);
		vector = LandingFloor(instance, around, allowUnlandable);
		if (vector.HasValue)
		{
			Vector3 valueOrDefault3 = vector.GetValueOrDefault();
			spots[num++] = valueOrDefault3;
		}
		return num;
	}

	private static void SortNearestFirst(Vector3[] spots, int count, Vector3 from)
	{
		for (int i = 1; i < count; i++)
		{
			Vector3 vector = spots[i];
			float num = GroundDistance.SquaredBetween(from, vector);
			int num2 = i;
			while (num2 > 0 && GroundDistance.SquaredBetween(from, spots[num2 - 1]) > num)
			{
				spots[num2] = spots[num2 - 1];
				num2--;
			}
			spots[num2] = vector;
		}
	}

	private static Vector3? LandingFloor(NavmeshIPC navmesh, Vector3 point, bool allowUnlandable)
	{
		Vector3 point2 = point;
		point2.Y = point.Y + 30f;
		return navmesh.PointOnFloor(point2, allowUnlandable, 3f);
	}

	private protected async Task<MapResult> RunHeldMap(TreasureSession session, TreasureProgress progress)
	{
		mapProgress = progress;
		huntClockLogged = false;
		MapFault = null;
		MapResult result;
		try
		{
			result = await PlayMap(session);
		}
		catch (Exception ex) when (!(ex is OperationCanceledException) && !CancelToken.IsCancellationRequested)
		{
			MapFault = ex;
			MapInProgress? activeMap = session.ActiveMap;
			result = Conclude(activeMap, activeMap?.Tier ?? default(TreasureTier), MapOutcome.Faulted);
		}
		mapProgress = null;
		if (result.Outcome == MapOutcome.Cancelled || CancelToken.IsCancellationRequested)
		{
			Diag("Map: stopped before it finished; the session keeps it for a resume.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			return result with
			{
				Outcome = MapOutcome.Cancelled
			};
		}
		if (result.PortalSeen || result.Refusal == MapRefusal.PortalDug)
		{
			MapInProgress activeMap2 = session.ActiveMap;
			if (activeMap2 != null)
			{
				session.PendingPortal = new PortalLead(activeMap2.CofferOpened ? activeMap2.CofferPosition : activeMap2.Spot.Position, activeMap2.PortalsBefore);
			}
		}
		MapInProgress activeMap3 = session.ActiveMap;
		Dictionary<uint, int> bagsBefore = ((activeMap3 != null && !activeMap3.CleanupBlocked) ? activeMap3.BagsBefore : null);
		bool flag = MapOutcomes.Final(result.Outcome);
		if (flag)
		{
			session.ActiveMap = null;
		}
		session.RecordMap(in result);
		if (flag)
		{
			LootCleanup.Note(bagsBefore);
		}
		progress.FinishMap(in result);
		Diag($"Map: {(result.HasTier ? result.Tier.Name : "no map")} ended {result.Outcome}{((result.Refusal == MapRefusal.None) ? string.Empty : $" ({result.Refusal})")}, {result.Gil} gil, {result.ItemCount} items in {result.Items.Length} stacks, portal {(result.PortalSeen ? "seen" : "not seen")}, {result.Duration.TotalSeconds:F0}s.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
		Announce(in result);
		return result;
	}

	private async Task<MapResult> PlayMap(TreasureSession session)
	{
		MapInProgress map = session.ActiveMap;
		if (map != null && map.CofferOpened)
		{
			return await ResumeHunt(map);
		}
		MapRefusal mapRefusal = MapRunReadiness.MapBlocker(Plugin.Instance.Catalog, out var tier, out var spot);
		if (mapRefusal != MapRefusal.None)
		{
			Diag($"Map: refused before it started: {mapRefusal}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			return MapResult.Refused(in tier, mapRefusal);
		}
		if (map == null || map.Tier.Rank != tier.Rank || map.Spot.LevelId != spot.LevelId)
		{
			map = (session.ActiveMap = new MapInProgress(tier, spot));
		}
		ShowMap(map);
		Diag($"Map: {tier.Name} (rank {tier.Rank}, spot {spot.SpotIndex}, Level {spot.LevelId}) in {spot.ZoneName} at {FormatPosition(spot.Position)}, flying {(spot.FlyingUnlocked ? "unlocked" : "locked")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.MapRun.ChatStarted, tier.Name, spot.ZoneName));
		await TopUpConsumables();
		if (Plugin.Instance.Configuration.ShareDigSpotWithParty)
		{
			ShareSpotWhenEnRoute(tier, spot, map, session);
		}
		if (!(await ReachSpot(map.Spot)))
		{
			return Conclude(map, in tier, CancelToken.IsCancellationRequested ? MapOutcome.Cancelled : MapOutcome.Unreachable);
		}
		DigResult digResult = await DigUp(map);
		return digResult.Answer switch
		{
			DigAnswer.Portal => Conclude(map, in tier, MapOutcome.Refused, MapRefusal.PortalDug), 
			DigAnswer.Refused => Conclude(map, in tier, MapOutcome.Refused, digResult.Refusal), 
			DigAnswer.NoMap => Conclude(map, in tier, MapOutcome.Refused, MapRefusal.NoMap), 
			DigAnswer.Unreachable => Conclude(map, in tier, MapOutcome.Unreachable), 
			DigAnswer.Cancelled => Conclude(map, in tier, MapOutcome.Cancelled), 
			DigAnswer.Found => await OpenCoffer(map, digResult.Fresh) switch
			{
				CofferStep.Opened => await FinishHunt(map), 
				CofferStep.PromptMismatch => Conclude(map, in tier, MapOutcome.Refused, MapRefusal.CofferPrompt), 
				CofferStep.Cancelled => Conclude(map, in tier, MapOutcome.Cancelled), 
				_ => Conclude(map, in tier, MapOutcome.Unreachable), 
			}, 
			_ => Conclude(map, in tier, MapOutcome.DigFailed), 
		};
	}

	private async Task<MapResult> ResumeHunt(MapInProgress map)
	{
		if (HuntStillOn(map))
		{
			Diag($"Map: picking the {map.Tier.Name} hunt up where it stood, {(Environment.TickCount64 - map.CofferOpenedAtMs) / 1000}s after its coffer opened, wave {map.Wave}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			ShowMap(map);
			return await FinishHunt(map);
		}
		bool flag = Messages.ArrivedSince(3752u, map.CofferOpenedAtMs);
		Diag($"Map: the {map.Tier.Name} hunt ended while the run was away from it ({(flag ? "its time ran out" : "it is gone")}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
		return Conclude(map, map.Tier, flag ? MapOutcome.TimedOut : MapOutcome.Unreachable);
	}

	private async Task<bool> ReachSpot(DigSpot spot)
	{
		EnterStep(TreasurePhase.Travelling);
		await HoldCombatMovementAndSettle("map-travel");
		if (!(await TravelTo(spot.TerritoryId, spot.Position, 2f)))
		{
			if (!CancelToken.IsCancellationRequested)
			{
				Warn("Map: could not reach the dig spot in " + spot.ZoneName + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			}
			return false;
		}
		if (!(await LandAndDismount(spot.Position, 0f, "map-land")))
		{
			if (!CancelToken.IsCancellationRequested)
			{
				Warn("Map: arrived above the dig spot in " + spot.ZoneName + " but could not land on it.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			}
			return false;
		}
		return !CancelToken.IsCancellationRequested;
	}

	private void ShareSpotWhenEnRoute(TreasureTier tier, DigSpot spot, MapInProgress map, TreasureSession session)
	{
		_ = ShareSpotWhenEnRouteAsync(tier, spot, map, session);
	}

	private async Task ShareSpotWhenEnRouteAsync(TreasureTier tier, DigSpot spot, MapInProgress map, TreasureSession session)
	{
		try
		{
			long deadline = Environment.TickCount64 + 900000;
			bool enRoute = false;
			while (Environment.TickCount64 < deadline)
			{
				if (CancelToken.IsCancellationRequested || !ReferenceEquals(session.ActiveMap, map))
				{
					return;
				}
				IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
				if (localPlayer == null || ECommons.DalamudServices.Svc.ClientState.TerritoryType != spot.TerritoryId)
				{
					await DelayMs(250);
					continue;
				}
				if (NavmeshIPC.Instance.IsBusy())
				{
					enRoute = true;
					break;
				}
				Vector3 delta = localPlayer.Position - spot.Position;
				if (delta.X * delta.X + delta.Z * delta.Z < 225f)
				{
					enRoute = true;
					break;
				}
				await DelayMs(250);
			}
			if (!enRoute)
			{
				return;
			}
			await DelayMs(3000);
			if (CancelToken.IsCancellationRequested || !ReferenceEquals(session.ActiveMap, map))
			{
				return;
			}
			if (Plugin.Instance.Configuration.ShareDigSpotWithParty && ECommons.DalamudServices.Svc.Party.Length > 1)
			{
				PartySpotShare.Share(in tier, in spot);
			}
		}
		catch (Exception exception)
		{
			Diag("Map: the deferred party share failed: " + exception.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
		}
	}

	private static bool HuntStillOn(MapInProgress map)
	{
		if (ECommons.DalamudServices.Svc.ClientState.TerritoryType == map.Spot.TerritoryId)
		{
			if (!TreasureHuntDirector.IsActive())
			{
				if (map.CofferId != 0L)
				{
					return !TreasureCoffers.Gone(map.CofferId);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void EnterStep(TreasurePhase phase)
	{
		CurrentPhase = phase;
		if (mapProgress != null && !CancelToken.IsCancellationRequested)
		{
			mapProgress.SetPhase(phase);
		}
	}

	private void ShowMap(MapInProgress map)
	{
		if (mapProgress != null && !CancelToken.IsCancellationRequested)
		{
			mapProgress.BeginMap(map.Tier, map.Spot);
			mapProgress.SetFight(map.Wave, 0);
		}
	}

	private void ShowFight(int wave, int guardsLeft)
	{
		if (mapProgress != null && !CancelToken.IsCancellationRequested)
		{
			mapProgress.SetFight(wave, guardsLeft);
		}
	}

	private void ReadHuntClock()
	{
		bool flag = TreasureHuntDirector.TryReadTimes(out var startTimestamp, out var endTimestamp);
		if (!huntClockLogged && (flag || startTimestamp != 0L || endTimestamp != 0L || TreasureHuntDirector.IsActive()))
		{
			huntClockLogged = true;
			Diag($"Map: hunt director {(TreasureHuntDirector.IsActive() ? "active" : "not found")}, start {startTimestamp}, end {endTimestamp}, server now {TreasureHuntDirector.ServerNow()}, read as a limit: {flag}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
		}
		if (flag && mapProgress != null && !CancelToken.IsCancellationRequested && mapProgress.HuntEndsAt != endTimestamp)
		{
			mapProgress.SetHuntEnd(endTimestamp);
		}
	}

	private void NotePortal(MapInProgress map)
	{
		if (map.PortalSeen || !map.CofferOpened)
		{
			return;
		}
		bool flag = Messages.ArrivedSince(3770u, map.CofferOpenedAtMs);
		IGameObject gameObject = TreasurePortals.FindNew(map.CofferPosition, 60f, map.PortalsBefore);
		if (flag || gameObject != null)
		{
			map.PortalSeen = true;
			string value = ((gameObject == null) ? "no portal object nearby" : $"portal object {gameObject.BaseId} at {FormatPosition(gameObject.Position)}");
			bool flag2 = WillEnterPortal();
			Diag($"Map: a portal appeared (message {(flag ? "seen" : "not seen")}, {value}); {(flag2 ? "it is entered once the coffer is looted" : "it is left alone")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.MapRun.cs");
			if (!flag2)
			{
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.MapRun.ChatPortal));
			}
		}
	}

	private static MapResult Conclude(MapInProgress? map, in TreasureTier tier, MapOutcome outcome, MapRefusal refusal = MapRefusal.None)
	{
		if (map == null || outcome == MapOutcome.Cancelled)
		{
			return new MapResult(tier, outcome, refusal, map?.PortalSeen ?? false, 0, ImmutableArray<ItemGain>.Empty, TimeSpan.Zero);
		}
		Dictionary<uint, int> bagsBefore = map.BagsBefore;
		int gil;
		ImmutableArray<ItemGain> items;
		if (bagsBefore != null)
		{
			(gil, items) = BagSnapshot.Gains(bagsBefore, BagSnapshot.Capture());
		}
		else
		{
			ImmutableArray<ItemGain> empty = ImmutableArray<ItemGain>.Empty;
			items = empty;
			gil = 0;
		}
		TimeSpan duration = TimeSpan.FromMilliseconds(Environment.TickCount64 - map.StartedAtMs);
		return new MapResult(tier, outcome, refusal, map.PortalSeen, gil, items, duration);
	}

	private static void Announce(in MapResult result)
	{
		if (!result.HasTier)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.MapRun.ChatRefused, Loc.T(MapOutcomes.Cause(in result))));
		}
		else if (result.Refusal != MapRefusal.PortalDug || !WillEnterPortal())
		{
			string name = result.Tier.Name;
			if (result.Outcome == MapOutcome.Looted)
			{
				string arg = result.Gil.ToString("N0", Loc.Culture);
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.Plural(L.MapRun.ChatLooted, result.ItemCount, name, arg));
			}
			else
			{
				string arg2 = Loc.T(MapOutcomes.Label(result.Outcome));
				string text = ((result.Refusal == MapRefusal.None) ? Loc.T(L.MapRun.ChatEnded, name, arg2) : Loc.T(L.MapRun.ChatEndedReason, name, arg2, Loc.T(MapOutcomes.Reason(result.Refusal))));
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + text);
			}
		}
	}

	private protected Task<bool> WaitForMessage(uint logMessageId, long sinceMs, int timeoutMs, string scope)
	{
		return WaitUntilTimed(() => Messages.ArrivedSince(logMessageId, sinceMs), timeoutMs, scope, 5);
	}

	private protected static bool WillEnterPortal()
	{
		if (Plugin.Instance.Configuration.DungeonEnterPortal)
		{
			return !PartyPresence.InParty() || Plugin.Instance.Configuration.PartyEnterPortal;
		}
		return false;
	}

	private protected async Task<PortalStep> EnterPortalAndClear(TreasureSession session, TreasureProgress progress)
	{
		PortalLead? pendingPortal = session.PendingPortal;
		session.PendingPortal = null;
		if (Plugin.Instance.Configuration.DungeonEnterPortal && pendingPortal.HasValue)
		{
			PortalLead portalLead = pendingPortal.GetValueOrDefault();
			if (PartyPresence.InParty() && !Plugin.Instance.Configuration.PartyEnterPortal)
			{
				Diag("Portal: in a party; the dungeon is left to the party.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatPortalInParty));
				return PortalStep.Skipped;
			}
			await DiscardNotedLoot(30000, "Portal");
			if (CancelToken.IsCancellationRequested)
			{
				return PortalStep.Stop;
			}
			if (!(await EnterPortal(portalLead)))
			{
				DutyWatcher.ReleaseDungeonEntryHold();
				if (CancelToken.IsCancellationRequested)
				{
					return PortalStep.Stop;
				}
				ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] " + Loc.T(L.Dungeon.ChatPortalNotEntered));
				return PortalStep.Skipped;
			}
			session.MarkOwnDungeon();
			return await ClearDungeonHere(session, progress);
		}
		return PortalStep.Skipped;
	}

	private protected async Task<PortalStep> ClearDungeonHere(TreasureSession session, TreasureProgress progress)
	{
		await WaitUntilTimed(() => !Zoning(), 30000, "dungeon settled");
		await WaitForNavmeshReady(30000);
		TreasureDungeonHandler treasureDungeonHandler = DungeonRegistry.Find(ECommons.DalamudServices.Svc.ClientState.TerritoryType);
		if (treasureDungeonHandler == null)
		{
			Warn($"Portal: territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType} ({TerritoryNames.Of(ECommons.DalamudServices.Svc.ClientState.TerritoryType)}) is no treasure dungeon the run knows.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
			ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatUnknownDungeon));
			return await WaitForPlayerToLeave(session);
		}
		progress.SetPhase(TreasurePhase.Fighting);
		DungeonResult dungeonResult = await RunDungeon(session, progress, treasureDungeonHandler);
		Exception dungeonFault = DungeonFault;
		if (dungeonFault != null)
		{
			session.RecordFault(dungeonFault, CancelToken);
			return PortalStep.Stop;
		}
		if (dungeonResult.Outcome == DungeonOutcome.Cancelled || CancelToken.IsCancellationRequested)
		{
			return PortalStep.Stop;
		}
		PortalStep portalStep = (DutyWatcher.InContent() ? (await WaitForPlayerToLeave(session)) : PortalStep.Cleared);
		PortalStep portalStep2 = portalStep;
		if (portalStep2 != PortalStep.Cleared)
		{
			return portalStep2;
		}
		session.ClearOwnDungeon();
		await WaitUntilTimed(() => !Zoning() && NpcInteraction.PlayerReady(), 30000, "back outside");
		await DiscardNotedLoot(20000, "Dungeon");
		return CancelToken.IsCancellationRequested ? PortalStep.Stop : PortalStep.Cleared;
	}

	private protected async Task<PortalStep?> PickUpDungeon(TreasureSession session, TreasureProgress progress)
	{
		if (!DungeonRegistry.IsDungeon(ECommons.DalamudServices.Svc.ClientState.TerritoryType))
		{
			if (session.ActiveDungeon != null)
			{
				Diag("Dungeon: the run is outside the dungeon it kept for a resume; it was finished by hand.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				session.ClearOwnDungeon();
				session.ActiveDungeon = null;
			}
			return null;
		}
		if (session.InOwnDungeon)
		{
			return await ClearDungeonHere(session, progress);
		}
		Diag("Dungeon: the character is in a treasure dungeon the run did not enter; it is left to the player.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
		ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatNotOurDungeon));
		return await WaitForPlayerToLeave(session);
	}

	private async Task<bool> EnterPortal(PortalLead lead)
	{
		uint startTerritory = ECommons.DalamudServices.Svc.ClientState.TerritoryType;
		Status = "Entering the portal";
		await WaitUntilTimed(() => Ours() != null, 8000, "portal object");
		DutyWatcher.HoldForDungeonEntry();
		for (int attempt = 1; attempt <= 3; attempt++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			await FightOffAttackers("portal");
			IGameObject portal = await ApproachObject(Ours, "the portal", "portal");
			if (portal == null)
			{
				Warn($"{"portal"}: no portal within {60f:F0}m to enter.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				return false;
			}
			bool flag = !(await ReadyToInteract("portal"));
			if (!flag)
			{
				flag = !(await HumanDelay(HumanAction.OpenCoffer, "portal"));
			}
			if (flag)
			{
				continue;
			}
			if (attempt == 1)
			{
				Diag($"{"portal"}: entering portal {portal.BaseId} at {FormatPosition(portal.Position)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				ECommons.DalamudServices.Svc.Chat.Print("[ATM] " + Loc.T(L.Dungeon.ChatEnteringPortal));
			}
			await InteractWithObject(portal, () => NpcInteraction.SelectYesnoOpen() || Zoning() || ECommons.DalamudServices.Svc.ClientState.TerritoryType != startTerritory, "portal");
			if (NpcInteraction.SelectYesnoOpen())
			{
				string text = NpcInteraction.SelectYesnoText();
				if (!PortalPrompt(text))
				{
					Warn("portal: the portal asks '" + text + "', which is not its known question; leaving it to you.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
					return false;
				}
				Diag("portal: the portal asks '" + text + "'; answering Yes.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				DialogDriver.Confirm();
			}
			await WaitUntilTimed(() => Zoning() || ECommons.DalamudServices.Svc.ClientState.TerritoryType != startTerritory, 5000, "portal answer");
			if (await WaitUntilTimed(() => !Zoning() && ECommons.DalamudServices.Svc.ClientState.TerritoryType != startTerritory, 30000, "into the dungeon"))
			{
				Diag($"{"portal"}: in {TerritoryNames.Of(ECommons.DalamudServices.Svc.ClientState.TerritoryType)} ({ECommons.DalamudServices.Svc.ClientState.TerritoryType}).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
				return true;
			}
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn($"{"portal"}: did not get into the dungeon after {3} attempts.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
		}
		return false;
		IGameObject? Ours()
		{
			return TreasurePortals.FindNew(lead.Near, 60f, lead.Before);
		}
	}

	private protected async Task<PortalStep> WaitForPlayerToLeave(TreasureSession session)
	{
		Status = "The dungeon is up to you; the run waits outside";
		long deadline = Environment.TickCount64 + 1800000;
		while (DutyWatcher.InContent() && Environment.TickCount64 < deadline)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return PortalStep.Stop;
			}
			await DelayMs(1000);
		}
		if (DutyWatcher.InContent())
		{
			Warn("Portal: still in the dungeon after the wait; the run ends here.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Portal.cs");
			return PortalStep.Stop;
		}
		session.ClearOwnDungeon();
		await WaitUntilTimed(() => !Zoning() && NpcInteraction.PlayerReady(), 30000, "back outside");
		return PortalStep.Cleared;
	}

	private static bool PortalPrompt(string prompt)
	{
		string[] array = PortalPromptFragments;
		if (array.Length == 0)
		{
			return false;
		}
		string folded = GameText.Fold(prompt);
		for (int i = 0; i < array.Length; i++)
		{
			if (!GameText.Contains(folded, array[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool Zoning()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51];
		}
		return true;
	}

	private static Vector3 PlayerPosition()
	{
		return ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position ?? default(Vector3);
	}

	protected async Task<bool> RepairGear()
	{
		Configuration configuration = Plugin.Instance.Configuration;
		float before = RepairOps.LowestEquippedConditionPercent();
		Diag($"Repair: lowest condition {before:F1}%, threshold {configuration.AutoRepairThresholdPercent}%, mode {configuration.RepairMode}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		ECommons.DalamudServices.Svc.Chat.Print($"{"[ATM]"} Repairing gear (lowest at {before:F0}%).");
		RepairMode repairMode = configuration.RepairMode;
		bool flag = (uint)repairMode <= 1u;
		bool flag2 = flag;
		repairMode = configuration.RepairMode;
		flag = ((repairMode == RepairMode.SelfThenNpc || repairMode == RepairMode.NpcOnly) ? true : false);
		bool allowNpc = flag;
		flag = flag2;
		if (flag)
		{
			flag = await TrySelfRepair();
		}
		bool flag3 = flag;
		if ((!flag3 & allowNpc) && !CancelToken.IsCancellationRequested)
		{
			flag3 = await RepairAtMender();
		}
		else if (!flag3 && !allowNpc && !CancelToken.IsCancellationRequested)
		{
			Warn("Repair: self-repair failed and NPC repair is off", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		}
		float value = RepairOps.LowestEquippedConditionPercent();
		if (flag3)
		{
			ECommons.DalamudServices.Svc.Chat.Print($"{"[ATM]"} Repair done. Lowest condition went from {before:F0}% to {value:F0}%.");
		}
		else if (!CancelToken.IsCancellationRequested)
		{
			ECommons.DalamudServices.Svc.Chat.PrintError($"{"[ATM]"} Repair failed; lowest condition is {value:F0}%. The log has the details.");
		}
		return flag3;
	}

	private async Task<bool> TrySelfRepair()
	{
		if (!RepairOps.HasDarkMatterForAllEquipped())
		{
			Diag("Repair: skipping self-repair, the bag lacks the Dark Matter grade some equipped piece needs", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			return false;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await SafeDismount("repair-dismount");
		}
		Status = "Opening Repair";
		Diag("Repair: using the Repair action", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		if (!RepairOps.TriggerRepairAction())
		{
			Diag("Repair: the Repair action was not sent (throttled, or no action manager)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			return false;
		}
		if (!(await WaitUntilTimed(RepairOps.RepairWindowOpen, 10000, "repair-self-window")))
		{
			return false;
		}
		if (await DriveRepairWindow())
		{
			return true;
		}
		Diag("Repair: self-repair did not lift the gear above the threshold", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		return false;
	}

	private async Task<bool> RepairAtMender()
	{
		RepairMender? repairMender = RepairOps.ResolveMender(Plugin.Instance.Configuration);
		if (repairMender.HasValue)
		{
			RepairMender mender = repairMender.GetValueOrDefault();
			string zoneName = TerritoryNames.Of(mender.TerritoryId);
			Diag($"Repair: heading to {mender.Name} in {zoneName} ({mender.TerritoryId}), BaseId {mender.DataId}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			if (!(await TravelTo(mender.TerritoryId, mender.Position, 4f)))
			{
				Warn("Repair: could not reach " + mender.Name + " in " + zoneName, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
				return false;
			}
			if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
			{
				await SafeDismount("repair-dismount-mender");
			}
			IGameObject npc = RepairOps.FindNearestObjectByBaseId(mender.DataId);
			if (npc == null)
			{
				Warn($"Repair: {mender.Name} (BaseId {mender.DataId}) is not in the object table near {mender.Position}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
				return false;
			}
			Status = "Talking to " + mender.Name;
			Diag("Repair: interacting with " + mender.Name, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			MoveOp interact = new MoveOp((MoveOp move) => move.Interact(npc, RepairOps.MenuOrWindowOpen, UiSkipOptions.Talk));
			await RunCancellable(interact, 15000, "repair-interact");
			Exception fault = interact.Fault;
			if (fault != null)
			{
				Warn("Repair: interacting with " + mender.Name + " failed: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
				return false;
			}
			if (!(await WaitUntilTimed(RepairOps.MenuOrWindowOpen, 10000, "repair-npc-menu")))
			{
				Warn("Repair: " + mender.Name + " opened neither a talk menu nor the Repair window", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
				return false;
			}
			bool flag = !RepairOps.RepairWindowOpen();
			if (flag)
			{
				flag = !(await PickRepairMenuEntry(mender.Name));
			}
			if (flag)
			{
				return false;
			}
			return await DriveRepairWindow();
		}
		Warn("Repair: NPC repair needs a Grand Company or a custom repair NPC", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] NPC repair needs a Grand Company or a custom repair NPC. Join a Grand Company, set a repair NPC, or switch to Self only.");
		return false;
	}

	private async Task<bool> PickRepairMenuEntry(string menderName)
	{
		int num = RepairOps.RepairMenuEntryIndex(out var matchedByText);
		Diag($"Repair: talk menu open; picking entry {num} ({(matchedByText ? "matched by its text" : "fallback index")})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		if (!RepairOps.ClickMenuEntry(num))
		{
			Warn($"Repair: could not pick entry {num} in {menderName}'s menu", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			return false;
		}
		if (await WaitUntilTimed(RepairOps.RepairWindowOpen, 10000, "repair-npc-window"))
		{
			return true;
		}
		Warn("Repair: " + menderName + " did not open the Repair window after the menu pick", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		return false;
	}

	private async Task<bool> DriveRepairWindow()
	{
		Status = "Repairing gear";
		if (!RepairOps.ClickRepairAll())
		{
			Diag("Repair: Repair All was not clicked; the window closed or the click was throttled", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			RepairOps.HideRepairWindow();
			return false;
		}
		if (!(await WaitUntilTimed(RepairOps.SelectYesnoOpen, 5000, "repair-confirm")))
		{
			Diag("Repair: no confirmation appeared; Repair All is likely disabled", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			RepairOps.HideRepairWindow();
			return false;
		}
		if (!RepairOps.ClickSelectYesno())
		{
			Diag("Repair: the confirmation closed before it could be accepted", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
			RepairOps.HideRepairWindow();
			return false;
		}
		await WaitForRepairToLand();
		RepairOps.HideRepairWindow();
		float num = RepairOps.LowestEquippedConditionPercent();
		Diag($"Repair: lowest condition now {num:F1}%", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Repair.cs");
		return num > (float)Plugin.Instance.Configuration.AutoRepairThresholdPercent + 5f;
	}

	private async Task WaitForRepairToLand()
	{
		long deadline = Environment.TickCount64 + 30000;
		bool sawAnimation = false;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Occupied39])
			{
				sawAnimation = true;
			}
			else if (sawAnimation)
			{
				break;
			}
			if (!RepairOps.RepairWindowOpen() && RepairOps.LowestEquippedConditionPercent() > 95f)
			{
				break;
			}
			await NextFrame(60);
		}
	}

	private protected async Task<bool> RecoverFromKnockout()
	{
		BossModIPC.Instance.ClearActive();
		NavmeshIPC.Instance.Stop();
		if (!IsKnockedOut())
		{
			return true;
		}
		CurrentPhase = TreasurePhase.Travelling;
		bool inParty = ECommons.DalamudServices.Svc.Party.Length > 0;
		bool flag = inParty;
		if (flag)
		{
			flag = await WaitForRaise();
		}
		if (flag)
		{
			Diag("Revive: raised where the character fell", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
			await DelayMs(1000);
			return true;
		}
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		Status = "Knocked out, returning to the home point";
		Diag("Revive: knocked out " + (inParty ? "with no raise coming" : "while solo") + "; answering the return prompt", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		SendReviveCommand(8);
		long deadline = Environment.TickCount64 + 60000;
		long nextReturnAt = Environment.TickCount64 + 1500;
		while (Environment.TickCount64 < deadline)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			bool flag2 = IsKnockedOut();
			bool flag3 = ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas] || ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51];
			if (!flag2 && !flag3)
			{
				await DelayMs(1000);
				Diag($"Revive: back on its feet in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
				return true;
			}
			if (flag2 && !flag3 && Environment.TickCount64 >= nextReturnAt)
			{
				SendReviveCommand(8);
				nextReturnAt = Environment.TickCount64 + 1500;
			}
			await DelayMs(250);
		}
		Warn($"Revive: the return to the home point did not complete within {60}s", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		return !IsKnockedOut();
	}

	private protected async Task<bool> EnsureStanding()
	{
		if (!IsKnockedOut())
		{
			return true;
		}
		Diag("Run: the character is knocked out; bringing it back before going on", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		bool flag = await RecoverFromKnockout();
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		if (flag)
		{
			return true;
		}
		Warn("Run: the character is still knocked out after the revive; stopping the run", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] The character could not get back on its feet, so the run stops.");
		return false;
	}

	private protected static bool IsKnockedOut()
	{
		return ECommons.DalamudServices.Svc.Condition[ConditionFlag.Unconscious];
	}

	private async Task<bool> WaitForRaise()
	{
		Status = "Knocked out, waiting for a raise";
		Diag($"Revive: knocked out in a party; waiting up to {30}s for a raise", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		long deadline = Environment.TickCount64 + 30000;
		while (Environment.TickCount64 < deadline)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return false;
			}
			if (!IsKnockedOut())
			{
				return true;
			}
			SendReviveCommand(5);
			await DelayMs(1000);
		}
		return !IsKnockedOut();
	}

	private void SendReviveCommand(int operation)
	{
		try
		{
			if (!GameMain.ExecuteCommand(200, operation))
			{
				Diag($"Revive: the revive command ({operation}) was not accepted", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
			}
		}
		catch (Exception ex)
		{
			Warn($"Revive: the revive command ({operation}) failed: {ex.Message}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Revive.cs");
		}
	}

	private async Task<LegPlan> PlanLeg(uint territoryId, Vector3 destination, float reachMeters, float mountMinMeters, bool mountingAllowed, bool groundStalled, string scope)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return new LegPlan(LegMode.OnFoot, destination, 0f, Reachable: true);
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			return new LegPlan(LegMode.Flight, destination, 0f, Reachable: true);
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving])
		{
			return new LegPlan(LegMode.Dive, destination, 0f, Reachable: true);
		}
		bool mounted = ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted];
		bool mountable = mountingAllowed && (mounted ? (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat]) : FreeToMount());
		bool flightAvailable = mountable && FlightAccess.IsAvailableIn(territoryId);
		float straight = Vector3.Distance(localPlayer.Position, destination);
		if (flightAvailable && (groundStalled || straight > 80f))
		{
			return new LegPlan(LegMode.Flight, destination, 0f, Reachable: true);
		}
		GroundRoute route = await ProbeGroundRoute(localPlayer.Position, destination);
		LegPlan plan = PlanFromRoute(in route, destination, straight, reachMeters, mountMinMeters, mountable, mounted, flightAvailable);
		Diag(scope + ": " + DescribeLegPlan(in plan, in route, straight, flightAvailable), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Route.cs");
		return plan;
	}

	private static LegPlan PlanFromRoute(in GroundRoute route, Vector3 destination, float straight, float reachMeters, float mountMinMeters, bool mountable, bool mounted, bool flightAvailable)
	{
		if (route.Kind == GroundRouteKind.Unknown)
		{
			return new LegPlan(LegModeFor(mountable && (mounted || straight > mountMinMeters), flightAvailable), destination, 0f, Reachable: true);
		}
		if (route.Kind != GroundRouteKind.Complete && !(route.ShortfallMeters <= reachMeters))
		{
			if (!flightAvailable)
			{
				return new LegPlan(LegMode.OnFoot, route.End, route.ShortfallMeters, Reachable: false);
			}
			return new LegPlan(LegMode.Flight, destination, 0f, Reachable: true);
		}
		LegMode legMode = LegModeFor(mountable && (mounted || route.LengthMeters > mountMinMeters), flightAvailable && route.LengthMeters > 80f);
		if (route.Kind != GroundRouteKind.Complete && legMode != LegMode.Flight)
		{
			return new LegPlan(legMode, route.End, route.ShortfallMeters, Reachable: true);
		}
		return new LegPlan(legMode, destination, 0f, Reachable: true);
	}

	private static LegMode LegModeFor(bool ride, bool fly)
	{
		if (!ride)
		{
			return LegMode.OnFoot;
		}
		if (!fly)
		{
			return LegMode.GroundMount;
		}
		return LegMode.Flight;
	}

	private static string DescribeLegPlan(in LegPlan plan, in GroundRoute route, float straight, bool flightAvailable)
	{
		string value = route.Kind switch
		{
			GroundRouteKind.Complete => $"the ground route is {route.LengthMeters:F0}m for {straight:F0}m straight", 
			GroundRouteKind.Partial => $"the ground route ends {route.ShortfallMeters:F0}m short of the spot after {route.LengthMeters:F0}m", 
			_ => $"no ground route answer for {straight:F0}m straight", 
		};
		string value2 = (plan.Reachable ? $"going {plan.Mode}" : "out of reach on the ground");
		return $"{value}, flight {(flightAvailable ? "available" : "unavailable")}; {value2}";
	}

	private async Task<GroundRoute> ProbeGroundRoute(Vector3 from, Vector3 to)
	{
		NavmeshIPC instance = NavmeshIPC.Instance;
		if (instance.NearestPoint(from).HasValue)
		{
			Vector3? vector = instance.NearestPoint(to);
			if (vector.HasValue)
			{
				Vector3 goal = vector.GetValueOrDefault();
				Task<List<Vector3>> pending = NavmeshPathfindIPC.Instance.Pathfind(from, goal, fly: false);
				if (pending == null)
				{
					return default;
				}
				long deadline = Environment.TickCount64 + 5000;
				while (!pending.IsCompleted)
				{
					if (CancelToken.IsCancellationRequested || Environment.TickCount64 >= deadline)
					{
						return default;
					}
					await NextFrame();
				}
				if (!pending.IsCompletedSuccessfully)
				{
					Diag("Route: the ground route query faulted: " + pending.Exception?.GetBaseException().Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Route.cs");
					return default;
				}
				return MeasureGroundRoute(pending.Result, from, goal);
			}
		}
		return default;
	}

	private static GroundRoute MeasureGroundRoute(List<Vector3>? waypoints, Vector3 from, Vector3 goal)
	{
		if (waypoints == null || waypoints.Count < 2)
		{
			return default;
		}
		int num = waypoints.Count - 2;
		float num2 = Vector3.Distance(from, waypoints[0]);
		for (int i = 1; i <= num; i++)
		{
			num2 += Vector3.Distance(waypoints[i - 1], waypoints[i]);
		}
		Vector3 vector = waypoints[num];
		float num3 = Vector3.Distance(vector, goal);
		if (!(num3 > 0.75f))
		{
			return new GroundRoute(GroundRouteKind.Complete, goal, num2, 0f);
		}
		return new GroundRoute(GroundRouteKind.Partial, vector, num2, num3);
	}

	private static MoveOp LegOperation(LegMode mode, Vector3 target, float tolerance, Func<bool>? stopCondition)
	{
		if (mode != LegMode.Dive)
		{
			return new MoveOp((MoveOp move) => move.MoveInZone(target, MovementFor(mode, tolerance), stopCondition));
		}
		return new MoveOp((MoveOp move) => move.DiveInZone(target, tolerance, stopCondition));
	}

	private static LegMode StepMode()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving])
		{
			return LegMode.OnFoot;
		}
		return LegMode.Dive;
	}

	private static MovementConfig MovementFor(LegMode mode, float tolerance)
	{
		return (mode switch
		{
			LegMode.Flight => flightMovement, 
			LegMode.GroundMount => groundMountMovement, 
			_ => walkMovement, 
		}).WithTolerance(tolerance);
	}

	private static Vector3? SnapSpotHeight(Vector3 point)
	{
		if (float.IsNaN(point.Y))
		{
			return SnapUnknownHeight(point);
		}
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3 vector = point;
		vector.Y = point.Y + 10f;
		Vector3 point2 = vector;
		return instance.PointOnFloor(point2, allowUnlandable: false, 5f) ?? instance.PointOnFloor(point2, allowUnlandable: true, 5f) ?? SnapUnknownHeight(point);
	}

	private static Vector3? SnapUnknownHeight(Vector3 point)
	{
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3? result = instance.HighestFloor(point, allowUnlandable: false, 5f) ?? instance.HighestFloor(point, allowUnlandable: true, 5f);
		if (result.HasValue)
		{
			return result;
		}
		float y = ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position.Y ?? 0f;
		Vector3 position = point;
		position.Y = y;
		return instance.NearestStandablePoint(position, 10f, 300f);
	}

	internal static string ConditionTag()
	{
		ICondition condition = ECommons.DalamudServices.Svc.Condition;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < conditionTagRules.Length; i++)
		{
			ConditionTagRule conditionTagRule = conditionTagRules[i];
			if (AnyFlagSet(condition, conditionTagRule.Flags))
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(',');
				}
				stringBuilder.Append(conditionTagRule.Tag);
			}
		}
		if (stringBuilder.Length != 0)
		{
			return stringBuilder.ToString();
		}
		return "grounded";
	}

	internal async Task PrepareForTeleport(string scope)
	{
		NavmeshIPC.Instance.Stop();
		await FightOffAttackers(scope);
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting])
		{
			Status = "Waiting for the cast to end before teleporting";
			Diag($"{scope}: casting ({ConditionTag()}), waiting up to {10}s for it to end", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
			await WaitUntilTimed(() => !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting], 10000, scope + "-wait-castable");
		}
		if (!CancelToken.IsCancellationRequested)
		{
			if (NotOnSolidGround())
			{
				await GroundForTeleport(scope);
			}
			if (!CancelToken.IsCancellationRequested && ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
			{
				Diag(scope + ": dismounting before teleport (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				await SafeDismount(scope + "-dismount");
			}
		}
	}

	internal async Task<bool> TryReturnHome(string scope)
	{
		uint startTerritory = ECommons.DalamudServices.Svc.ClientState.TerritoryType;
		Diag(scope + ": teleport not starting (" + ConditionTag() + "); casting Return to the home aetheryte to clear a stuck teleport", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
		Status = "Returning home to clear a stuck teleport";
		long deadline = Environment.TickCount64 + 30000;
		long nextCastAt = 0L;
		int confirmations = 0;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != startTerritory)
			{
				await DelayMs(5000);
				return true;
			}
			if (TryConfirmReturnPrompt())
			{
				confirmations++;
				if (confirmations == 1)
				{
					Diag(scope + ": answered Yes to the Return confirmation", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				}
			}
			else if (Environment.TickCount64 >= nextCastAt && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Casting] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51])
			{
				UseGeneralAction(8u);
				nextCastAt = Environment.TickCount64 + 3000;
			}
			await DelayMs(250);
		}
		if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != startTerritory)
		{
			return true;
		}
		Diag($"{scope}: Return home did not complete within {30}s", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
		return false;
	}

	private unsafe static bool TryConfirmReturnPrompt()
	{
		if (!GenericHelpers.TryGetAddonByName<AtkUnitBase>("SelectYesno", out var AddonPtr) || !GenericHelpers.IsAddonReady(AddonPtr))
		{
			return false;
		}
		AddonMaster.SelectYesno selectYesno = new AddonMaster.SelectYesno(AddonPtr);
		if (selectYesno.Addon->PromptText == null || !IsReturnPrompt(selectYesno.Text))
		{
			return false;
		}
		selectYesno.Yes();
		return true;
	}

	private static bool IsReturnPrompt(string promptText)
	{
		string prompt = WithoutReturnPromptSpacing(promptText);
		ExcelSheet<Addon> excelSheet = ECommons.DalamudServices.Svc.Data.GetExcelSheet<Addon>();
		for (int i = 0; i < ReturnPromptAddonRows.Length; i++)
		{
			Addon? rowOrDefault = excelSheet.GetRowOrDefault(ReturnPromptAddonRows[i]);
			if (rowOrDefault.HasValue && MatchesReturnPromptRow(prompt, rowOrDefault.GetValueOrDefault().Text))
			{
				return true;
			}
		}
		return false;
	}

	private static bool MatchesReturnPromptRow(string prompt, ReadOnlySeString rowText)
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = new StringBuilder();
		int num = 0;
		foreach (ReadOnlySePayload item in rowText)
		{
			if (item.Type == ReadOnlySePayloadType.Text)
			{
				((num == 0) ? stringBuilder : stringBuilder2).Append(Encoding.UTF8.GetString(item.Body.Span));
				continue;
			}
			bool flag = item.Type == ReadOnlySePayloadType.Macro;
			if (flag)
			{
				MacroCode macroCode = item.MacroCode;
				bool flag2 = ((macroCode == MacroCode.NewLine || macroCode == MacroCode.SoftHyphen || macroCode == MacroCode.NonBreakingSpace) ? true : false);
				flag = flag2;
			}
			if (!flag)
			{
				num++;
			}
		}
		string text = WithoutReturnPromptSpacing(stringBuilder.ToString());
		string text2 = WithoutReturnPromptSpacing(stringBuilder2.ToString());
		switch (num)
		{
		case 0:
			if (text.Length > 0)
			{
				return prompt == text;
			}
			return false;
		case 1:
			if (prompt.Length > text.Length + text2.Length && prompt.StartsWith(text, StringComparison.Ordinal))
			{
				return prompt.EndsWith(text2, StringComparison.Ordinal);
			}
			break;
		}
		return false;
	}

	private static string WithoutReturnPromptSpacing(string text)
	{
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		foreach (char c in text)
		{
			if (!char.IsWhiteSpace(c) && c != '\u00ad')
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	internal async Task<bool> TeleportToTerritory(uint territoryId, Vector3 destination, string label, int perAttemptTimeoutMs, int attempts = 4)
	{
		if (ECommons.DalamudServices.Svc.ClientState.TerritoryType == territoryId)
		{
			return true;
		}
		string value = TerritoryNames.Of(territoryId);
		bool viaGateway = ZoneAetherytes.TryFindGateway(territoryId, out var gateway);
		uint hopTerritoryId;
		Vector3 hopDestination;
		if (viaGateway)
		{
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != gateway.TerritoryId && !ZoneAetherytes.IsAttuned(gateway.AetheryteId))
			{
				Warn($"{label}: {gateway.Name}, the way into {value}, is not attuned; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				return false;
			}
			if (ZoneAetherytes.HasAethernetStops(territoryId) && !ZoneAetherytes.TryFindEntryNode(territoryId, destination, out var _))
			{
				Warn($"{label}: no aethernet stop of {gateway.Name} into {value} is attuned; attune one first; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				return false;
			}
			hopTerritoryId = gateway.TerritoryId;
			hopDestination = gateway.Position;
			Diag($"{label}: {value} owns no aetheryte; going through {gateway.Name} and its aethernet", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
		}
		else
		{
			if (!ZoneAetherytes.TryFindNearest(territoryId, destination, out var nearest))
			{
				Warn((ZoneAetherytes.AttunableIdsIn(territoryId).Length == 0) ? $"{label}: {value} ({territoryId}) has no aetheryte to teleport to; giving up" : $"{label}: no aetheryte in {value} ({territoryId}) is attuned; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				return false;
			}
			hopTerritoryId = territoryId;
			hopDestination = nearest.Position;
			Diag($"{label}: {nearest.Name} is the attuned aetheryte nearest the destination in {value}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
		}
		int maxAttempts = (viaGateway ? Math.Min(attempts, 3) : attempts);
		bool returnedHome = false;
		int stalls = 0;
		int faults = 0;
		for (int attempt = 1; attempt <= maxAttempts; attempt++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType == territoryId)
			{
				return true;
			}
			string scope = $"{label}#{attempt}";
			await PrepareForTeleport(scope);
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			bool flag = ECommons.DalamudServices.Svc.ClientState.TerritoryType != hopTerritoryId;
			if (flag)
			{
				flag = await HumanDelay(HumanAction.Teleport, scope);
			}
			if (flag)
			{
				MoveOp operation = new MoveOp((MoveOp move) => move.Teleport(hopTerritoryId, hopDestination, allowSameZoneTeleport: false));
				bool flag2 = await RunCancellable(operation, perAttemptTimeoutMs, scope, StuckDetector.IdleStallAbort(8000));
				Exception fault = operation.Fault;
				if (fault != null)
				{
					faults++;
					Diag($"{scope} teleport faulted ({faults}/{2}): {fault.Message}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				}
				else if (!flag2)
				{
					stalls++;
				}
			}
			if (viaGateway && ECommons.DalamudServices.Svc.ClientState.TerritoryType == hopTerritoryId)
			{
				await RideAethernetInto(territoryId, destination, gateway, scope);
			}
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType == territoryId)
			{
				return true;
			}
			if (faults >= 2)
			{
				Diag($"{label}: teleport rejected {faults} times, not a stuck cast; giving up without Return", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				break;
			}
			if (returnedHome || stalls < 2)
			{
				await DelayMs(2000);
				continue;
			}
			returnedHome = true;
			await TryReturnHome(label);
		}
		return ECommons.DalamudServices.Svc.ClientState.TerritoryType == territoryId;
	}

	private static bool NotOnSolidGround()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving])
		{
			return ECommons.DalamudServices.Svc.Condition[ConditionFlag.Swimming];
		}
		return true;
	}

	private static bool AnyFlagSet(ICondition condition, ConditionFlag[] flags)
	{
		for (int i = 0; i < flags.Length; i++)
		{
			if (condition[flags[i]])
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static void UseGeneralAction(uint generalActionId)
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null)
		{
			ptr->UseAction(ActionType.GeneralAction, generalActionId, 3758096384uL, 0u, ActionManager.UseActionMode.None, 0u, null);
		}
	}

	private async Task GroundForTeleport(string scope)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 position = localPlayer.Position;
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3? vector = ((!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight]) ? instance.NearestStandablePoint(position, 30f, 30f) : (instance.PointOnFloor(position, allowUnlandable: false, 30f) ?? instance.NearestStandablePoint(position, 30f, 30f)));
		if (vector.HasValue)
		{
			Vector3 solidGround = vector.GetValueOrDefault();
			float num = Vector3.Distance(position, solidGround);
			if (!(num < 2f))
			{
				Status = "Returning to solid ground before teleporting";
				Diag($"{scope}: off solid ground ({ConditionTag()}); relocating ~{num:F0}m to a reachable point before teleport", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
				string label = scope + "-ground";
				MoveOp operation = new MoveOp((MoveOp moveOp) => moveOp.MoveInZone(solidGround, MovementConfig.Everything.WithTolerance(3f), null));
				await RunCancellable(operation, 20000, label, StuckDetector.MoveStallAbort(label));
			}
		}
		else
		{
			Warn(scope + ": off solid ground (" + ConditionTag() + ") with no reachable mesh point to relocate to; teleport may fail", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
		}
	}

	private async Task RideAethernetInto(uint territoryId, Vector3 destination, ZoneGateway gateway, string scope)
	{
		Status = "Riding the aethernet from " + gateway.Name;
		await WaitForNavmeshReady(60000, 60);
		if (!CancelToken.IsCancellationRequested)
		{
			Vector3 aim = destination;
			if (ZoneAetherytes.TryFindEntryNode(territoryId, destination, out var entry))
			{
				aim = entry.Position;
				Diag($"{scope}: reached {gateway.Name}; riding its aethernet to {entry.Name} in territory {territoryId}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
			}
			else
			{
				Diag($"{scope}: reached {gateway.Name}; riding its aethernet into territory {territoryId}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
			}
			MoveOp operation = new MoveOp((MoveOp move) => move.Aethernet(territoryId, aim));
			await RunCancellable(operation, 90000, scope + "-aethernet");
			Exception fault = operation.Fault;
			if (fault != null)
			{
				Diag(scope + ": aethernet leg faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Teleport.cs");
			}
		}
	}

	protected async Task<bool> TravelTo(uint territoryId, Vector3 destination, float arriveWithin, bool groundStalled = false)
	{
		string zoneName = TerritoryNames.Of(territoryId);
		Diag($"Travel: to {zoneName} ({territoryId}) at {FormatPosition(destination)} within {arriveWithin:F1}m, starting in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType} ({ConditionTag()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		for (int entry = 1; entry <= 2; entry++)
		{
			if (!(await WaitForPlayerReady()))
			{
				return false;
			}
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != territoryId)
			{
				if (!(await EnterTerritory(territoryId, destination, zoneName)))
				{
					return false;
				}
				await NoteTeleportLanding();
			}
			ZoneTravelResult zoneTravelResult = await TravelWithinZone(territoryId, destination, arriveWithin, zoneName, groundStalled);
			if (zoneTravelResult != ZoneTravelResult.LeftZone)
			{
				return zoneTravelResult == ZoneTravelResult.Arrived;
			}
			Diag($"Travel: left {zoneName} on the way (now in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}); heading back in", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		}
		Warn("Travel: kept leaving " + zoneName + " on the way; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		return false;
	}

	private async Task<bool> WaitForPlayerReady()
	{
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		if (PlayerReady())
		{
			return true;
		}
		Status = "Waiting for the character to be ready";
		bool flag = await WaitUntilTimed(PlayerReady, 30000, "travel-player-ready");
		if (!flag && !CancelToken.IsCancellationRequested)
		{
			Warn("Travel: the character never became ready to move", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		}
		return flag;
	}

	private async Task<bool> EnterTerritory(uint territoryId, Vector3 destination, string zoneName)
	{
		Diag($"Travel: in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType}, teleporting toward {zoneName}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		bool reached = false;
		await RunWithStatusPinned("Teleporting to " + zoneName, async () =>
		{
			reached = await TeleportToTerritory(territoryId, destination, "travel-teleport", 60000);
		});
		if (reached)
		{
			return true;
		}
		if (!CancelToken.IsCancellationRequested)
		{
			Warn($"Travel: could not reach {zoneName} (still in territory {ECommons.DalamudServices.Svc.ClientState.TerritoryType})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		}
		return false;
	}

	private async Task<ZoneTravelResult> TravelWithinZone(uint territoryId, Vector3 destination, float arriveWithin, string zoneName, bool groundStalled)
	{
		await WaitForNavmeshReady(60000, 60);
		if (CancelToken.IsCancellationRequested)
		{
			return ZoneTravelResult.Failed;
		}
		Vector3 target = SnapToFloor(destination);
		if (!Arrived(target, destination, arriveWithin))
		{
			await TryTeleportShortcut(territoryId, target, "travel-shortcut", TeleportPurpose.Shortcut);
			await TryAethernetShortcut(territoryId, target);
		}
		bool mountingAllowed = TerritoryAllowsMount(territoryId);
		int budgetMs = TravelBudgetMs(target);
		long deadline = Environment.TickCount64 + budgetMs;
		int stalls = 0;
		int falseStarts = 0;
		int landmassTeleports = 0;
		bool teleportRecoveryUsed = false;
		bool waterEscapeUsed = false;
		int leg = 1;
		while (true)
		{
			if (CancelToken.IsCancellationRequested)
			{
				return ZoneTravelResult.Failed;
			}
			if (ECommons.DalamudServices.Svc.ClientState.TerritoryType != territoryId)
			{
				return ZoneTravelResult.LeftZone;
			}
			if (Arrived(target, destination, arriveWithin))
			{
				Diag($"Travel: arrived in {zoneName}, {DistanceTo(destination):F1}m from the spot ({ConditionTag()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				return ZoneTravelResult.Arrived;
			}
			long remainingMs = deadline - Environment.TickCount64;
			if (remainingMs <= 0)
			{
				Warn($"Travel: ran out of time ({budgetMs / 1000}s) {DistanceTo(target):F0}m short of the spot in {zoneName}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				return ZoneTravelResult.Failed;
			}
			string scope = $"travel-leg#{leg}";
			LegPlan plan = await PlanLeg(territoryId, target, arriveWithin, 30f, mountingAllowed, groundStalled || stalls > 0, scope);
			if (CancelToken.IsCancellationRequested)
			{
				return ZoneTravelResult.Failed;
			}
			if (!plan.Reachable)
			{
				if (landmassTeleports < 2)
				{
					landmassTeleports++;
					if (await TryTeleportToConnectedAetheryte(territoryId, target, arriveWithin, scope))
					{
						goto IL_0a84;
					}
				}
				Warn($"Travel: no ground route reaches the spot in {zoneName} from here or from an attuned aetheryte (the nearest floor is {plan.ShortfallMeters:F0}m short of it), and flying is not available; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				return ZoneTravelResult.Failed;
			}
			LegOutcome legOutcome = await RunTravelLeg(plan, target, arriveWithin, mountingAllowed, (int)remainingMs, scope, zoneName);
			if (legOutcome != LegOutcome.Remount && !CancelToken.IsCancellationRequested && !Arrived(target, destination, arriveWithin))
			{
				if (legOutcome == LegOutcome.MountFailed)
				{
					mountingAllowed = false;
					Diag(scope + ": could not mount here; walking the rest of the way", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				}
				if (legOutcome == LegOutcome.FalseStart && falseStarts < 3)
				{
					falseStarts++;
					await RecoverFromFalseStart(scope, falseStarts);
				}
				else
				{
					NavmeshIPC.Instance.Stop();
					if (!(await RecoverIfOffMesh(territoryId, target, scope)))
					{
						stalls++;
						if (stalls >= 5)
						{
							if (waterEscapeUsed || !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving])
							{
								break;
							}
							waterEscapeUsed = true;
							Warn($"Travel: stuck {stalls} times under water {DistanceTo(target):F0}m short of the spot in {zoneName}; teleporting out of the water", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
							if (!(await TryTeleportShortcut(territoryId, target, scope + "-water", TeleportPurpose.Water)))
							{
								break;
							}
							stalls = 0;
						}
						else
						{
							if (stalls >= 3 && !teleportRecoveryUsed)
							{
								teleportRecoveryUsed = true;
								if (await TryTeleportShortcut(territoryId, target, scope + "-recovery", TeleportPurpose.Recovery))
								{
									goto IL_0a84;
								}
							}
							if (stalls >= 2)
							{
								await Unstick(scope, target, stalls);
							}
							else
							{
								Diag(scope + ": re-pathing from here", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
							}
						}
					}
				}
			}
			goto IL_0a84;
			IL_0a84:
			leg++;
		}
		Warn($"Travel: stuck {stalls} times {DistanceTo(target):F0}m short of the spot in {zoneName}; giving up", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		return ZoneTravelResult.Failed;
	}

	private async Task<LegOutcome> RunTravelLeg(LegPlan plan, Vector3 target, float arriveWithin, bool mountingAllowed, int watchdogMs, string scope, string zoneName)
	{
		bool ride = plan.Rides;
		bool canRemount = mountingAllowed && !ride;
		string text;
		switch (plan.Mode)
		{
		case LegMode.Dive:
			text = "Swimming to the spot in " + zoneName;
			break;
		case LegMode.GroundMount:
		case LegMode.Flight:
			text = "Riding to the spot in " + zoneName;
			break;
		default:
			text = "Walking to the spot in " + zoneName;
			break;
		}
		string label = text;
		bool remount = false;
		MoveStallTracker tracker = new MoveStallTracker();
		long nextProgressLogAt = Environment.TickCount64 + 15000;
		Diag($"{scope}: going {plan.Mode}, {DistanceTo(target):F0}m to go", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		long startedAt = Environment.TickCount64;
		MoveOp operation = LegOperation(plan.Mode, plan.Target, plan.ToleranceFor(arriveWithin), StopCondition);
		bool flag = await RunCancellable(operation, watchdogMs, scope, AbortIfStalled);
		if (remount)
		{
			Diag($"{scope}: free to mount with {DistanceTo(target):F0}m to go; stopping to mount", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			return LegOutcome.Remount;
		}
		Exception fault = operation.Fault;
		if (fault != null)
		{
			Diag(scope + ": faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		}
		bool flag2 = operation.Fault != null || !flag;
		if ((ride & flag2) && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			return LegOutcome.MountFailed;
		}
		if (operation.Fault != null)
		{
			return LegOutcome.Faulted;
		}
		if (!flag)
		{
			return LegOutcome.Stalled;
		}
		return (Environment.TickCount64 - startedAt < 1500) ? LegOutcome.FalseStart : LegOutcome.EndedShort;
		bool AbortIfStalled()
		{
			if (Environment.TickCount64 >= nextProgressLogAt)
			{
				nextProgressLogAt = Environment.TickCount64 + 15000;
				Diag($"{scope}: {DistanceTo(target):F0}m to go, navigating {NavmeshIPC.Instance.IsRunning()}, {ConditionTag()}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			}
			StallKind stallKind = tracker.Check();
			if (stallKind == StallKind.None)
			{
				return false;
			}
			Diag($"{scope}: stalled ({stallKind}) {DistanceTo(target):F0}m short of the spot", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			return true;
		}
		bool StopCondition()
		{
			Status = label;
			if (WithinReach(target, arriveWithin))
			{
				return true;
			}
			if (!canRemount || !FreeToMount() || ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted] || DistanceTo(target) <= 30f)
			{
				return false;
			}
			remount = true;
			return true;
		}
	}

	private async Task RecoverFromFalseStart(string scope, int falseStarts)
	{
		Diag($"{scope}: the path was dropped within {1500}ms of starting ({falseStarts}/{3}; {DescribeOutsideMovement()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		CancelDescent();
		if (!(await WaitForStillness(1500)) && !outsideMovementWarned && !CancelToken.IsCancellationRequested)
		{
			outsideMovementWarned = true;
			Warn(scope + ": the character keeps moving on its own, so every path is dropped as soon as it starts. If the pathfinder's 'Cancel current path on player movement input' setting is on, turn it off; a held movement key, auto-run or a drifting controller does the same.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			ECommons.DalamudServices.Svc.Chat.PrintError("[ATM] The character keeps moving on its own, so paths are dropped as soon as they start. Turn off the pathfinder's 'cancel path on movement input' setting, and check that no key or auto-run is held.");
		}
	}

	private async Task<bool> WaitForStillness(int budgetMs)
	{
		long deadline = Environment.TickCount64 + budgetMs;
		Vector3? anchor = null;
		long stillSinceMs = Environment.TickCount64;
		while (Environment.TickCount64 < deadline && !CancelToken.IsCancellationRequested)
		{
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				long tickCount = Environment.TickCount64;
				Vector3 position = localPlayer.Position;
				if (!anchor.HasValue || Vector3.Distance(anchor.Value, position) > 0.2f)
				{
					anchor = position;
					stillSinceMs = tickCount;
				}
				else if (tickCount - stillSinceMs >= 300)
				{
					return true;
				}
			}
			await DelayMs(100);
		}
		return false;
	}

	private async Task<bool> RecoverIfOffMesh(uint territoryId, Vector3 target, string scope)
	{
		if (!StuckDetector.IsOffMesh() || StandsAtTeleportLanding(scope))
		{
			return false;
		}
		await DelayMs(1000);
		if (CancelToken.IsCancellationRequested || !StuckDetector.IsOffMesh())
		{
			return false;
		}
		Vector3 position = ECommons.DalamudServices.Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;
		Warn($"{scope}: no floor of the world within {5f:F0}m of {FormatPosition(position)} ({ConditionTag()}); the character is off the world's surface, teleporting out", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		return await TryTeleportShortcut(territoryId, target, scope + "-offmesh", TeleportPurpose.OffMesh);
	}

	private async Task NoteTeleportLanding()
	{
		if (await WaitForPlayerReady())
		{
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				teleportLanding = localPlayer.Position;
				teleportLandingTerritoryId = ECommons.DalamudServices.Svc.ClientState.TerritoryType;
				teleportLandingTrustLogged = false;
			}
		}
	}

	private bool StandsAtTeleportLanding(string scope)
	{
		Vector3? vector = teleportLanding;
		if (vector.HasValue)
		{
			Vector3 valueOrDefault = vector.GetValueOrDefault();
			if (teleportLandingTerritoryId == ECommons.DalamudServices.Svc.ClientState.TerritoryType)
			{
				IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
				if (localPlayer != null && !(Vector3.Distance(localPlayer.Position, valueOrDefault) >= 50f))
				{
					if (!teleportLandingTrustLogged)
					{
						teleportLandingTrustLogged = true;
						Diag($"{scope}: no seeded floor within {5f:F0}m of {FormatPosition(localPlayer.Position)}, but the last teleport landed {Vector3.Distance(localPlayer.Position, valueOrDefault):F0}m from here, so this is ground ({ConditionTag()})", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
					}
					return true;
				}
			}
		}
		return false;
	}

	private async Task<bool> TryTeleportShortcut(uint territoryId, Vector3 target, string label, TeleportPurpose purpose)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				if (!ZoneAetherytes.TryFindNearest(territoryId, target, out var nearest))
				{
					return false;
				}
				float num = GroundDistance.Between(localPlayer.Position, target);
				float num2 = GroundDistance.Between(nearest.Position, target);
				float num3 = GroundDistance.Between(localPlayer.Position, nearest.Position);
				if (!(purpose switch
				{
					TeleportPurpose.Shortcut => num - num2 >= 300f, 
					TeleportPurpose.Recovery => num3 >= 50f && num2 < num, 
					_ => true, 
				}))
				{
					return false;
				}
				Diag(purpose switch
				{
					TeleportPurpose.Shortcut => $"{label}: {nearest.Name} is {num2:F0}m from the spot against {num:F0}m from here; teleporting", 
					TeleportPurpose.Recovery => $"{label}: teleporting to {nearest.Name} to get unstuck, {num2:F0}m from the spot", 
					TeleportPurpose.Water => $"{label}: teleporting to {nearest.Name} to get out of the water, {num2:F0}m from the spot", 
					_ => $"{label}: teleporting to {nearest.Name} to get back onto the world, {num2:F0}m from the spot", 
				}, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				return await TeleportToAetheryte(territoryId, nearest, label);
			}
		}
		return false;
	}

	private async Task<bool> TryTeleportToConnectedAetheryte(uint territoryId, Vector3 target, float reachMeters, string scope)
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				Vector3 here = localPlayer.Position;
				ReadOnlyMemory<ZoneAetheryte> aetherytes = ZoneAetherytes.TeleportableIn(territoryId);
				NavmeshIPC navmesh = NavmeshIPC.Instance;
				ZoneAetheryte? connected = null;
				float shortest = float.MaxValue;
				for (int index = 0; index < aetherytes.Length; index++)
				{
					if (CancelToken.IsCancellationRequested)
					{
						return false;
					}
					ZoneAetheryte aetheryte = aetherytes.Span[index];
					if (!ZoneAetherytes.IsAttuned(aetheryte.Id) || GroundDistance.Between(here, aetheryte.Position) < 50f)
					{
						continue;
					}
					Vector3? vector = navmesh.HighestFloor(aetheryte.Position, allowUnlandable: false, 10f) ?? navmesh.HighestFloor(aetheryte.Position, allowUnlandable: true, 10f);
					if (vector.HasValue)
					{
						Vector3 valueOrDefault = vector.GetValueOrDefault();
						GroundRoute groundRoute = await ProbeGroundRoute(valueOrDefault, target);
						bool num = groundRoute.Kind == GroundRouteKind.Complete || (groundRoute.Kind == GroundRouteKind.Partial && groundRoute.ShortfallMeters <= reachMeters);
						Diag($"{scope}: from {aetheryte.Name} the ground route is {groundRoute.Kind}, {groundRoute.LengthMeters:F0}m long and {groundRoute.ShortfallMeters:F0}m short of the spot", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
						if (num && !(groundRoute.LengthMeters >= shortest))
						{
							shortest = groundRoute.LengthMeters;
							connected = aetheryte;
						}
					}
				}
				if (connected.HasValue)
				{
					ZoneAetheryte valueOrDefault2 = connected.GetValueOrDefault();
					Diag($"{scope}: the spot is on another landmass; {valueOrDefault2.Name} reaches it over {shortest:F0}m of ground, teleporting there", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
					return await TeleportToAetheryte(territoryId, valueOrDefault2, scope + "-landmass");
				}
				return false;
			}
		}
		return false;
	}

	private async Task<bool> TeleportToAetheryte(uint territoryId, ZoneAetheryte aetheryte, string label)
	{
		bool moved = false;
		await RunWithStatusPinned("Teleporting to " + aetheryte.Name, async () =>
		{
			await PrepareForTeleport(label);
			if (await HumanDelay(HumanAction.Teleport, label))
			{
				IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
				if (localPlayer != null)
				{
					Vector3 before = localPlayer.Position;
					MoveOp operation = new MoveOp((MoveOp move) => move.Teleport(territoryId, aetheryte.Position, allowSameZoneTeleport: true));
					await RunCancellable(operation, 60000, label, StuckDetector.IdleStallAbort(8000));
					Exception fault = operation.Fault;
					if (fault != null)
					{
						Diag(label + ": teleport faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
					}
					else
					{
						IPlayerCharacter localPlayer2 = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
						moved = localPlayer2 != null && Vector3.Distance(before, localPlayer2.Position) >= 3f;
					}
				}
			}
		});
		if (!moved)
		{
			Diag(label + ": the teleport to " + aetheryte.Name + " did not move the character; carrying on from here", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			return false;
		}
		await WaitForNavmeshReady(60000, 60);
		await NoteTeleportLanding();
		return true;
	}

	private async Task TryAethernetShortcut(uint territoryId, Vector3 target)
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			return;
		}
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null || !ZoneAetherytes.TryFindAethernetShortcut(territoryId, localPlayer.Position, target, out var shortcut))
		{
			return;
		}
		Diag($"Travel: riding the aethernet from {shortcut.Source.Name} to {shortcut.Destination.Name}, about {shortcut.SavedMeters:F0}m shorter than walking", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		await RunWithStatusPinned("Riding the aethernet to " + shortcut.Destination.Name, async () =>
		{
			MoveOp operation = new MoveOp((MoveOp move) => move.Aethernet(territoryId, shortcut.Destination.Position));
			await RunCancellable(operation, 90000, "travel-aethernet");
			Exception fault = operation.Fault;
			if (fault != null)
			{
				Diag("Travel: the aethernet ride faulted: " + fault.Message + "; walking instead", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			}
		});
		await WaitForNavmeshReady(60000, 60);
	}

	private async Task Unstick(string scope, Vector3 target, int stalls)
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			Diag(scope + ": stuck in the air (" + ConditionTag() + ")", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			await BackOffInFlight(scope);
			return;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving])
		{
			await RiseToSurface(scope);
			return;
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Swimming])
		{
			Diag(scope + ": stuck in the water (" + ConditionTag() + "); re-pathing", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			return;
		}
		Status = "Getting unstuck";
		Diag(scope + ": stuck (" + ConditionTag() + "); jumping and stepping off the snag", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		UseGeneralAction(2u);
		await DelayMs(1000);
		if (CancelToken.IsCancellationRequested)
		{
			return;
		}
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 position = localPlayer.Position;
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3? vector = instance.NearestStandablePoint(position, 6f, 6f);
		if (!vector.HasValue || Vector3.Distance(position, vector.Value) < 1.5f)
		{
			vector = SideStep(instance, position, target, stalls);
		}
		if (vector.HasValue)
		{
			Vector3 destination = vector.GetValueOrDefault();
			string text = scope + "-step";
			Diag($"{text}: stepping {Vector3.Distance(position, destination):F1}m to {FormatPosition(destination)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
			MoveOp operation = new MoveOp((MoveOp move) => move.MoveInZone(destination, walkMovement.WithTolerance(0.5f), null));
			await RunCancellable(operation, 8000, text, StuckDetector.MoveStallAbort(text));
		}
	}

	private async Task RiseToSurface(string scope)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 position = localPlayer.Position;
		Vector3? vector = NavmeshIPC.Instance.HighestFloor(position, allowUnlandable: false, 5f);
		if (vector.HasValue)
		{
			Vector3 surface = vector.GetValueOrDefault();
			if (!(surface.Y <= position.Y))
			{
				Status = "Swimming up to the surface";
				string riseScope = scope + "-surface";
				Diag($"{riseScope}: stuck under water ({ConditionTag()}); rising {surface.Y - position.Y:F0}m to {FormatPosition(surface)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				MoveOp operation = new MoveOp((MoveOp move) => move.DiveInZone(surface, 3f, () => !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving]));
				await RunCancellable(operation, 60000, riseScope, StuckDetector.MoveStallAbort(riseScope));
				Exception fault = operation.Fault;
				if (fault != null)
				{
					Diag(riseScope + ": faulted: " + fault.Message, "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
				}
				return;
			}
		}
		Diag($"{scope}: stuck under water ({ConditionTag()}) with no seeded floor above {FormatPosition(position)}; re-pathing", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
	}

	private static Vector3? SideStep(NavmeshIPC navmesh, Vector3 position, Vector3 target, int stalls)
	{
		Vector2 value = new Vector2(target.X - position.X, target.Z - position.Z);
		if (value.LengthSquared() < 2.25f)
		{
			return null;
		}
		value = Vector2.Normalize(value);
		Vector2 vector = ((stalls % 2 == 0) ? new Vector2(0f - value.Y, value.X) : new Vector2(value.Y, 0f - value.X));
		Vector3 position2 = position + new Vector3(vector.X * 4f, 0f, vector.Y * 4f);
		Vector3? vector2 = navmesh.NearestStandablePoint(position2, 3f, 3f);
		if (vector2.HasValue)
		{
			Vector3 valueOrDefault = vector2.GetValueOrDefault();
			if (Vector3.Distance(position, valueOrDefault) >= 1.5f)
			{
				return valueOrDefault;
			}
		}
		return null;
	}

	private Vector3 SnapToFloor(Vector3 destination)
	{
		NavmeshIPC instance = NavmeshIPC.Instance;
		Vector3 vector = destination;
		vector.Y = destination.Y + 3f;
		Vector3 point = vector;
		Vector3? vector2 = instance.PointOnFloor(point, allowUnlandable: false, 5f) ?? instance.PointOnFloor(point, allowUnlandable: true, 5f);
		Vector3 vector3;
		if (vector2.HasValue)
		{
			Vector3 valueOrDefault = vector2.GetValueOrDefault();
			if (destination.Y - valueOrDefault.Y <= 10f)
			{
				vector3 = valueOrDefault;
				goto IL_008f;
			}
		}
		vector3 = instance.NearestStandablePoint(destination) ?? destination;
		goto IL_008f;
		IL_008f:
		Vector3 vector4 = vector3;
		float num = Vector3.Distance(destination, vector4);
		if (num >= 1f)
		{
			Diag($"Travel: destination snapped {num:F1}m onto the floor at {FormatPosition(vector4)}", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Travel.cs");
		}
		return vector4;
	}

	private static bool PlayerReady()
	{
		if (ECommons.DalamudServices.Svc.Objects.LocalPlayer != null && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51];
		}
		return false;
	}

	private static bool FreeToMount()
	{
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Swimming])
		{
			return !ECommons.DalamudServices.Svc.Condition[ConditionFlag.Diving];
		}
		return false;
	}

	private static bool Arrived(Vector3 target, Vector3 destination, float arriveWithin)
	{
		if (!WithinReach(target, arriveWithin))
		{
			return WithinReach(destination, arriveWithin);
		}
		return true;
	}

	private static float DistanceTo(Vector3 target)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return float.MaxValue;
		}
		return Vector3.Distance(localPlayer.Position, target);
	}

	private static int TravelBudgetMs(Vector3 target)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		float num = ((localPlayer != null) ? Vector3.Distance(localPlayer.Position, target) : 0f) / 3f * 1000f;
		return (int)Math.Min(900000f, 60000f + num);
	}

	private static bool TerritoryAllowsMount(uint territoryId)
	{
		return ECommons.DalamudServices.Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.Mount ?? false;
	}

	private static string FormatPosition(Vector3 position)
	{
		return $"({position.X:F1}, {position.Y:F1}, {position.Z:F1})";
	}

	protected void NoteMapFinished()
	{
		mapsSinceBreak++;
	}

	protected async Task<bool> RunUpkeep()
	{
		Configuration configuration = Plugin.Instance.Configuration;
		bool repairDue = UpkeepRepairDue(configuration);
		bool breakDue = UpkeepBreakDue(configuration);
		bool cleanupDue = UpkeepCleanupDue(configuration);
		if (!repairDue && !breakDue && !cleanupDue && !UpkeepConsumablesDue(configuration))
		{
			return false;
		}
		if (!(await UpkeepWaitUntilFree()))
		{
			return false;
		}
		if (cleanupDue)
		{
			await RunScheduledCleanup();
		}
		if (repairDue && !CancelToken.IsCancellationRequested)
		{
			await RunScheduledRepair();
		}
		if (breakDue && !CancelToken.IsCancellationRequested)
		{
			await RunScheduledBreak(configuration);
		}
		if (!CancelToken.IsCancellationRequested && UpkeepConsumablesDue(configuration))
		{
			await RefreshConsumables(configuration);
		}
		return true;
	}

	private bool UpkeepRepairDue(Configuration configuration)
	{
		if (configuration.AutoRepair && Environment.TickCount64 >= repairRetryAtMs)
		{
			return RepairOps.NeedsRepair(configuration.AutoRepairThresholdPercent);
		}
		return false;
	}

	private bool UpkeepBreakDue(Configuration configuration)
	{
		if (configuration.CityBreaksEnabled && Environment.TickCount64 >= breakRetryAtMs)
		{
			return mapsSinceBreak >= Math.Max(1, configuration.HumanizerMapsBeforeBreak);
		}
		return false;
	}

	private static bool UpkeepCleanupDue(Configuration configuration)
	{
		if (configuration.AutoDiscard)
		{
			return LootCleanup.HasPending;
		}
		return false;
	}

	private static bool UpkeepConsumablesDue(Configuration configuration)
	{
		if (configuration.AutoConsume && configuration.AutoConsumeItems.Count > 0)
		{
			return FoodOps.AnyNeeded(configuration);
		}
		return false;
	}

	private static bool UpkeepCharacterFree()
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer != null && !localPlayer.IsDead && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas])
		{
			return !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51];
		}
		return false;
	}

	private async Task<bool> UpkeepWaitUntilFree()
	{
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		await FightOffAttackers("upkeep");
		if (CancelToken.IsCancellationRequested)
		{
			return false;
		}
		if (UpkeepCharacterFree())
		{
			return true;
		}
		Diag("Upkeep: something is due but the character is busy (" + ConditionTag() + "); trying again after the next map", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
		return false;
	}

	private Task RunScheduledCleanup()
	{
		return DiscardNotedLoot(20000, "Upkeep");
	}

	private protected async Task DiscardNotedLoot(int timeoutMs, string scope)
	{
		if (!Plugin.Instance.Configuration.AutoDiscard || !LootCleanup.HasPending || CancelToken.IsCancellationRequested)
		{
			return;
		}
		Status = "Discarding loot";
		Diag($"{scope}: discarding {LootCleanup.Pending.Count} kinds of noted loot", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
		LootCleanup.Start();
		if (!(await WaitUntilTimed(() => !LootCleanup.Running, timeoutMs, "loot-cleanup")) && LootCleanup.Running)
		{
			LootCleanup.Stop();
			if (!CancelToken.IsCancellationRequested)
			{
				Warn($"{scope}: the loot cleanup did not finish in {timeoutMs / 1000}s; the rest waits for the next cleanup", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
			}
		}
	}

	private async Task RunScheduledRepair()
	{
		if (!(await RepairGear()) && !CancelToken.IsCancellationRequested)
		{
			repairRetryAtMs = Environment.TickCount64 + 600000;
			Warn($"Upkeep: the repair did not finish; the next try waits {10} minutes", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
		}
	}

	private async Task RunScheduledBreak(Configuration configuration)
	{
		uint cityTerritoryId = PickBreakCity(configuration);
		if (cityTerritoryId == 0)
		{
			Diag("Upkeep: a city break is due but no listed city is ticked; skipping it", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
			mapsSinceBreak = 0;
			return;
		}
		int num = RollBreakMinutes(configuration);
		Diag($"Upkeep: {mapsSinceBreak} maps since the last break (every {configuration.HumanizerMapsBeforeBreak}); taking a {num}m break", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
		if (await TakeCityBreak(cityTerritoryId, num * 60000))
		{
			mapsSinceBreak = 0;
		}
		else if (!CancelToken.IsCancellationRequested)
		{
			breakRetryAtMs = Environment.TickCount64 + 300000;
			Warn($"Upkeep: could not reach {TerritoryNames.Of(cityTerritoryId)} for the break; the next try waits {5} minutes", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
		}
	}

	private protected async Task TopUpConsumables()
	{
		Configuration configuration = Plugin.Instance.Configuration;
		if (!CancelToken.IsCancellationRequested && UpkeepConsumablesDue(configuration) && UpkeepCharacterFree())
		{
			await RefreshConsumables(configuration);
		}
	}

	private async Task RefreshConsumables(Configuration configuration)
	{
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted])
		{
			await SafeDismount("upkeep-dismount-consume");
		}
		if (ECommons.DalamudServices.Svc.Condition[ConditionFlag.Mounted] || ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			Diag("Upkeep: cannot eat right now (" + ConditionTag() + "); trying again after the next map", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
			return;
		}
		float minimumSeconds = FoodOps.MinimumBuffSeconds(configuration);
		List<ConsumableEntry> items = configuration.AutoConsumeItems;
		for (int index = 0; index < items.Count; index++)
		{
			if (CancelToken.IsCancellationRequested)
			{
				break;
			}
			ConsumableEntry entry = items[index];
			if (!FoodOps.HasStatus(entry.StatusId, minimumSeconds) && FoodOps.IsAvailable(entry))
			{
				Status = "Consuming " + entry.Name;
				Diag($"Upkeep: consuming {entry.Name} (status {entry.StatusId} missing or under {configuration.AutoConsumeMinMinutes}m)", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.Upkeep.cs");
				await WaitUntilTimed(() => ConsumeUntilBuffed(entry, minimumSeconds), 6000, $"consume-{entry.ItemId}", 100);
			}
		}
	}

	private static bool ConsumeUntilBuffed(ConsumableEntry entry, float minimumSeconds)
	{
		if (FoodOps.HasStatus(entry.StatusId, minimumSeconds) || ECommons.DalamudServices.Svc.Condition[ConditionFlag.InCombat])
		{
			return true;
		}
		FoodOps.UseConsumable(entry);
		return false;
	}

	private static uint PickBreakCity(Configuration configuration)
	{
		ReadOnlySpan<BreakCity> all = BreakCities.All;
		HashSet<uint> humanizerCities = configuration.HumanizerCities;
		int num = 0;
		for (int i = 0; i < all.Length; i++)
		{
			if (humanizerCities.Contains(all[i].TerritoryId))
			{
				num++;
			}
		}
		if (num == 0)
		{
			return 0u;
		}
		int num2 = Random.Shared.Next(num);
		for (int j = 0; j < all.Length; j++)
		{
			if (humanizerCities.Contains(all[j].TerritoryId))
			{
				if (num2 == 0)
				{
					return all[j].TerritoryId;
				}
				num2--;
			}
		}
		return 0u;
	}

	private static int RollBreakMinutes(Configuration configuration)
	{
		int num = Math.Max(1, configuration.HumanizerBreakMinMinutes);
		int num2 = Math.Max(num, configuration.HumanizerBreakMaxMinutes);
		return Random.Shared.Next(num, num2 + 1);
	}

	internal static bool WithinReach(Vector3 destination, float tolerance)
	{
		IPlayerCharacter localPlayer = ECommons.DalamudServices.Svc.Objects.LocalPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		Vector3 position = localPlayer.Position;
		if (!ECommons.DalamudServices.Svc.Condition[ConditionFlag.InFlight])
		{
			return Vector3.Distance(position, destination) <= tolerance + 2f;
		}
		if (GroundDistance.Between(position, destination) <= tolerance + 2f)
		{
			return MathF.Abs(position.Y - destination.Y) <= tolerance + 6f;
		}
		return false;
	}

	internal Task<bool> DismountViaOp(string label, int watchdogMs = 30000, Func<bool>? abortIf = null)
	{
		return RunCancellable(new MoveOp((MoveOp move) => move.DismountNow()), watchdogMs, label, abortIf);
	}

	internal async Task<bool> ChangeWorld(uint worldId, string scope, uint gatewayAetheryteId = 0u)
	{
		if (Worlds.Current == worldId)
		{
			return true;
		}
		LifestreamIPC lifestream = LifestreamIPC.Instance;
		string name = Worlds.NameOf(worldId);
		if (!lifestream.IsAvailable)
		{
			Warn(scope + ": Lifestream is not loaded, so the run cannot travel to " + name + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.World.cs");
			return false;
		}
		if (lifestream.IsBusy())
		{
			Warn(scope + ": Lifestream is busy with something else, so the run does not travel to " + name + ".", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.World.cs");
			return false;
		}
		await PrepareForTeleport(scope);
		if (!(await HumanDelay(HumanAction.Teleport, scope)))
		{
			return false;
		}
		using (CancelToken.Register(lifestream.Abort))
		{
			Status = "Travelling to " + name;
			Diag($"{scope}: asking Lifestream to visit {name} ({worldId}) from {Worlds.NameOf(Worlds.Current)}, gateway aetheryte {(LifestreamIPC.IsGateway(gatewayAetheryteId) ? gatewayAetheryteId.ToString() : "Lifestream default")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.World.cs");
			lifestream.ChangeWorld(name, gatewayAetheryteId);
			if (!(await WaitUntilTimed(() => Worlds.Current == worldId && !lifestream.IsBusy() && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas] && !ECommons.DalamudServices.Svc.Condition[ConditionFlag.BetweenAreas51] && NpcInteraction.PlayerReady(), 180000, scope + "-world")))
			{
				lifestream.Abort();
				if (!CancelToken.IsCancellationRequested)
				{
					Warn($"{scope}: did not reach {name} within {180}s; still on {Worlds.NameOf(Worlds.Current)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.World.cs");
				}
				return false;
			}
			Diag($"{scope}: on {name} now, in {TerritoryNames.Of(ECommons.DalamudServices.Svc.ClientState.TerritoryType)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Tasks\\AutoCommon.World.cs");
			await WaitForNavmeshReady(30000);
			return !CancelToken.IsCancellationRequested;
		}
	}
}
