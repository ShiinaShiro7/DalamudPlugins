using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Ipc;
using ShiroAutoTreasureMaps.Core.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Game.Watchers;

internal sealed class TankbusterWatcher : IDisposable
{
	private enum Press : byte
	{
		Now,
		Done
	}

	private const byte SingleTargetCastType = 1;

	private const byte CircleCastType = 2;

	private const float MinCastSeconds = 1.5f;

	private const float MitigateWithinSeconds = 6f;

	private const long MitigationWindowMs = 7000L;

	private const uint ActionKind = 1u;

	private const uint HelperBaseId = 9020u;

	private const float ShortMitigationHpRatio = 0.8f;

	private const float ShortMitigationBossHpRatio = 0.5f;

	private const long BossFightMs = 90000L;

	private const float PackHpRatio = 0.4f;

	private const int PackAttackers = 3;

	private const long PackCooldownMs = 20000L;

	private const float WarriorHealHpRatio = 0.5f;

	private const float AuroraHpRatio = 0.8f;

	private const long BossModReapplyMs = 5000L;

	private const uint Rampart = 7531u;

	private const uint RawIntuition = 3551u;

	private const uint Vengeance = 44u;

	private const uint ThrillOfBattle = 40u;

	private const uint Equilibrium = 3552u;

	private const uint Sheltron = 3542u;

	private const uint Bulwark = 22u;

	private const uint Sentinel = 17u;

	private const uint TheBlackestNight = 7393u;

	private const uint Oblation = 25754u;

	private const uint ShadowWall = 3636u;

	private const uint DarkMind = 3634u;

	private const uint HeartOfStone = 16161u;

	private const uint Camouflage = 16140u;

	private const uint Nebula = 16148u;

	private const uint Aurora = 16151u;

	private const uint Bloodwhetting = 25751u;

	private const uint Damnation = 36923u;

	private const uint HolySheltron = 25746u;

	private const uint Guardian = 36920u;

	private const uint ShadowedVigil = 36927u;

	private const uint HeartOfCorundum = 25758u;

	private const uint GreatNebula = 36935u;

	private const uint AuroraStatus = 1835u;

	private static readonly Dictionary<uint, uint[]> mitigationStatuses = new Dictionary<uint, uint[]>
	{
		[7531u] = new uint[1] { 1191u },
		[3551u] = new uint[1] { 735u },
		[25751u] = new uint[2] { 2678u, 2679u },
		[44u] = new uint[1] { 89u },
		[36923u] = new uint[1] { 3832u },
		[3542u] = new uint[1] { 1856u },
		[25746u] = new uint[2] { 2674u, 2675u },
		[17u] = new uint[1] { 74u },
		[36920u] = new uint[1] { 3829u },
		[22u] = new uint[1] { 77u },
		[7393u] = new uint[1] { 1178u },
		[3636u] = new uint[1] { 747u },
		[36927u] = new uint[1] { 3835u },
		[25754u] = new uint[1] { 2682u },
		[3634u] = new uint[1] { 746u },
		[16161u] = new uint[1] { 1840u },
		[25758u] = new uint[2] { 2683u, 2684u },
		[16148u] = new uint[1] { 1834u },
		[36935u] = new uint[1] { 3838u },
		[16140u] = new uint[1] { 1832u }
	};

	private static readonly uint[] warriorMitigations = new uint[3] { 3551u, 44u, 7531u };

	private static readonly uint[] paladinMitigations = new uint[4] { 3542u, 17u, 7531u, 22u };

	private static readonly uint[] darkKnightMitigations = new uint[5] { 7393u, 3636u, 7531u, 25754u, 3634u };

	private static readonly uint[] gunbreakerMitigations = new uint[4] { 16161u, 16148u, 7531u, 16140u };

	private static readonly uint[] bossTankbusters = new uint[16]
	{
		38261u, 38274u, 43607u, 43615u, 43623u, 43630u, 43638u, 43650u, 43668u, 43682u,
		43698u, 43716u, 43725u, 43748u, 43768u, 43784u
	};

	private HashSet<(uint Caster, uint Action)> handled = new HashSet<(uint, uint)>();

	private HashSet<(uint Caster, uint Action)> stillCasting = new HashSet<(uint, uint)>();

	private long windowEndsAtMs;

	private bool bossModMitigationHeld;

	private long bossModNextApplyMs;

	private (uint Caster, uint Action) answering;

	private readonly List<uint> pressed = new List<uint>();

	private long lastTankbusterMs = -4611686018427387904L;

	private long lastPackMs = -4611686018427387904L;

	public TankbusterWatcher()
	{
		Svc.Framework.Update += OnUpdate;
	}

	public void Dispose()
	{
		Svc.Framework.Update -= OnUpdate;
		HoldBossModMitigation(hold: false);
	}

	private unsafe void OnUpdate(IFramework _)
	{
		Plugin instance = Plugin.Instance;
		TreasureController controller = instance.Controller;
		IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
		uint[] array = ((localPlayer == null) ? null : MitigationsFor(localPlayer.ClassJob.RowId));
		bool flag = instance.Configuration.TankbusterMitigation && controller.Running && !controller.Paused && array != null;
		HoldBossModMitigation(flag);
		if (!flag || array == null || localPlayer == null || localPlayer.IsDead || !Svc.Condition[ConditionFlag.InCombat])
		{
			handled.Clear();
			return;
		}
		stillCasting.Clear();
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = Environment.TickCount64 < windowEndsAtMs;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (!(gameObject is IBattleNpc { IsCasting: not false } battleNpc) || gameObject.IsDead || battleNpc.CastTargetObjectId != localPlayer.GameObjectId || battleNpc.CastActionType != 1)
			{
				continue;
			}
			bool flag5 = Array.IndexOf(bossTankbusters, battleNpc.CastActionId) >= 0;
			bool num;
			if (battleNpc.BaseId != 9020)
			{
				if (battleNpc.BattleNpcKind != BattleNpcSubKind.Combatant)
				{
					continue;
				}
				num = !battleNpc.IsHostile();
			}
			else
			{
				num = !flag5;
			}
			if (num)
			{
				continue;
			}
			(uint, uint) tuple = (battleNpc.EntityId, battleNpc.CastActionId);
			bool flag6 = flag3;
			(uint, uint) tuple2 = tuple;
			(uint, uint) tuple3 = answering;
			flag3 = flag6 | (tuple2.Item1 == tuple3.Item1 && tuple2.Item2 == tuple3.Item2);
			if (handled.Contains(tuple))
			{
				stillCasting.Add(tuple);
			}
			else
			{
				if (battleNpc.TotalCastTime < 1.5f || battleNpc.TotalCastTime - battleNpc.CurrentCastTime > 6f || (!flag5 && !AimedAtOne(battleNpc.CastActionId)) || (flag4 && !flag5) || flag2)
				{
					continue;
				}
				tuple3 = answering;
				tuple2 = tuple;
				if (tuple3.Item1 != tuple2.Item1 || tuple3.Item2 != tuple2.Item2)
				{
					answering = tuple;
					pressed.Clear();
				}
				flag3 = true;
				if (flag5)
				{
					lastTankbusterMs = Environment.TickCount64;
				}
				flag2 = true;
				if (!FreeToAct())
				{
					continue;
				}
				string text = $"{battleNpc.Name} casts {ActionName(battleNpc.CastActionId)} on the character ({battleNpc.TotalCastTime:F1}s{(flag5 ? ", a boss's tankbuster" : string.Empty)})";
				if (NextPress(array, flag5, localPlayer, pressed, out var actionId) == Press.Now)
				{
					if (ActionManager.Instance()->UseAction(ActionType.Action, actionId, localPlayer.GameObjectId, 0u, ActionManager.UseActionMode.None, 0u, null))
					{
						pressed.Add(actionId);
						RunLog.Info($"Tankbuster: {text}; used {ActionName(actionId)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
					}
					continue;
				}
				stillCasting.Add(tuple);
				if (pressed.Count > 0)
				{
					windowEndsAtMs = Environment.TickCount64 + 7000;
					flag4 = true;
					if (flag5 && pressed.Count == 1 && pressed[0] == ActionManager.Instance()->GetAdjustedActionId(array[0]))
					{
						RunLog.Info("Tankbuster: " + text + "; no bigger cooldown is ready.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
					}
				}
				else
				{
					RunLog.Info((actionId != 0) ? $"Tankbuster: {text}; {ActionName(actionId)} is already up." : ("Tankbuster: " + text + ", but no mitigation is ready."), "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
				}
			}
		}
		HashSet<(uint, uint)> hashSet = stillCasting;
		HashSet<(uint, uint)> hashSet2 = handled;
		handled = hashSet;
		stillCasting = hashSet2;
		if (!flag3)
		{
			answering = default;
			pressed.Clear();
		}
		if (!flag2)
		{
			bool bossUp = Environment.TickCount64 - lastTankbusterMs < 90000;
			MitigateByHp(array, localPlayer, bossUp, Attackers(localPlayer));
		}
	}

	private static int Attackers(IPlayerCharacter player)
	{
		int num = 0;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject is IBattleNpc { BattleNpcKind: BattleNpcSubKind.Combatant } battleNpc && !gameObject.IsDead && battleNpc.TargetObjectId == player.GameObjectId && battleNpc.IsHostile())
			{
				num++;
			}
		}
		return num;
	}

	private void HoldBossModMitigation(bool hold)
	{
		if (!hold)
		{
			if (bossModMitigationHeld)
			{
				bossModMitigationHeld = false;
				bossModNextApplyMs = 0L;
				BossModIPC.Instance.ClearTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.xan.TankAI", "Personal mits");
				RunLog.Info("Tankbuster: the combat plugin's tank module uses its personal mitigations again.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
			}
			return;
		}
		long tickCount = Environment.TickCount64;
		if (tickCount >= bossModNextApplyMs)
		{
			bossModNextApplyMs = tickCount + 5000;
			bool flag = BossModIPC.Instance.AddTransientStrategy("Auto Treasure Maps", "BossMod.Autorotation.xan.TankAI", "Personal mits", "Disabled");
			if (flag && !bossModMitigationHeld)
			{
				RunLog.Info("Tankbuster: the combat plugin's tank module leaves the personal mitigations to this plugin while the run is on.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
			}
			bossModMitigationHeld = flag;
		}
	}

	private static uint[]? MitigationsFor(uint classJobId)
	{
		switch (classJobId)
		{
		case 1u:
		case 19u:
			return paladinMitigations;
		case 3u:
		case 21u:
			return warriorMitigations;
		case 32u:
			return darkKnightMitigations;
		case 37u:
			return gunbreakerMitigations;
		default:
			return null;
		}
	}

	private static bool AimedAtOne(uint actionId)
	{
		bool flag = Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(actionId, out var row);
		if (flag)
		{
			byte castType = row.CastType;
			bool flag2 = (uint)(castType - 1) <= 1u;
			flag = flag2;
		}
		return flag;
	}

	private unsafe static Press NextPress(uint[] mitigations, bool tankbuster, IPlayerCharacter player, List<uint> pressed, out uint actionId)
	{
		actionId = 0u;
		ActionManager* ptr = ActionManager.Instance();
		if (ptr == null)
		{
			return Press.Done;
		}
		uint adjustedActionId = ptr->GetAdjustedActionId(mitigations[0]);
		uint num = MitigationUp(ptr, mitigations, player);
		if (!(tankbuster ? BuffUp(player, adjustedActionId) : (num != 0)) && !pressed.Contains(adjustedActionId) && Ready(ptr, adjustedActionId, player))
		{
			actionId = adjustedActionId;
			return Press.Now;
		}
		if (tankbuster && !BigPressed(ptr, mitigations, pressed) && BigUp(ptr, mitigations, player) == 0)
		{
			uint num2 = ReadyBig(ptr, mitigations, player);
			if (num2 != 0)
			{
				actionId = num2;
				return Press.Now;
			}
		}
		actionId = num;
		return Press.Done;
	}

	private unsafe static bool BigPressed(ActionManager* actions, uint[] mitigations, List<uint> pressed)
	{
		for (int i = 1; i < mitigations.Length; i++)
		{
			if (pressed.Contains(actions->GetAdjustedActionId(mitigations[i])))
			{
				return true;
			}
		}
		return false;
	}

	private unsafe static uint BigUp(ActionManager* actions, uint[] mitigations, IPlayerCharacter player)
	{
		for (int i = 1; i < mitigations.Length; i++)
		{
			uint adjustedActionId = actions->GetAdjustedActionId(mitigations[i]);
			if (BuffUp(player, adjustedActionId))
			{
				return adjustedActionId;
			}
		}
		return 0u;
	}

	private unsafe static uint ReadyBig(ActionManager* actions, uint[] mitigations, IPlayerCharacter player)
	{
		for (int i = 1; i < mitigations.Length; i++)
		{
			uint adjustedActionId = actions->GetAdjustedActionId(mitigations[i]);
			if (Ready(actions, adjustedActionId, player))
			{
				return adjustedActionId;
			}
		}
		return 0u;
	}

	private unsafe static bool FreeToAct()
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr != null && ptr->AnimationLock <= 0f)
		{
			return !ptr->ActionQueued;
		}
		return false;
	}

	private unsafe void MitigateByHp(uint[] mitigations, IPlayerCharacter player, bool bossUp, int attackers)
	{
		ActionManager* ptr = ActionManager.Instance();
		if (ptr == null || player.MaxHp == 0 || !FreeToAct())
		{
			return;
		}
		float num = (float)player.CurrentHp / (float)player.MaxHp;
		uint adjustedActionId = ptr->GetAdjustedActionId(mitigations[0]);
		float num2 = (bossUp ? 0.5f : 0.8f);
		if (num < num2 && !BuffUp(player, adjustedActionId) && UseByHp(ptr, adjustedActionId, player, num))
		{
			return;
		}
		long tickCount = Environment.TickCount64;
		if (num < 0.4f && attackers >= 3 && tickCount - lastPackMs >= 20000 && BigUp(ptr, mitigations, player) == 0)
		{
			uint num3 = ReadyBig(ptr, mitigations, player);
			if (num3 != 0 && UseByHp(ptr, num3, player, num))
			{
				lastPackMs = tickCount;
				RunLog.Info($"Tankbuster: {attackers} enemies are hitting the character; used {ActionName(num3)} for the pack.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
				return;
			}
		}
		if (mitigations == warriorMitigations && num < 0.5f)
		{
			if (!UseByHp(ptr, 40u, player, num))
			{
				UseByHp(ptr, 3552u, player, num);
			}
		}
		else if (mitigations == gunbreakerMitigations && num < 0.8f && !StatusUp(player, 1835u))
		{
			UseByHp(ptr, 16151u, player, num);
		}
	}

	private unsafe static bool UseByHp(ActionManager* actions, uint actionId, IPlayerCharacter player, float ratio)
	{
		if (!Ready(actions, actionId, player) || !actions->UseAction(ActionType.Action, actionId, player.GameObjectId, 0u, ActionManager.UseActionMode.None, 0u, null))
		{
			return false;
		}
		RunLog.Info($"Tankbuster: HP at {ratio:P0}; used {ActionName(actionId)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Game\\Watchers\\TankbusterWatcher.cs");
		return true;
	}

	private unsafe static bool Ready(ActionManager* actions, uint actionId, IPlayerCharacter player)
	{
		return actions->GetActionStatus(ActionType.Action, actionId, player.GameObjectId, checkRecastActive: true, checkCastingActive: true, null) == 0;
	}

	private unsafe static uint MitigationUp(ActionManager* actions, uint[] mitigations, IPlayerCharacter player)
	{
		for (int i = 0; i < mitigations.Length; i++)
		{
			uint adjustedActionId = actions->GetAdjustedActionId(mitigations[i]);
			if (BuffUp(player, adjustedActionId))
			{
				return adjustedActionId;
			}
		}
		return 0u;
	}

	private static bool BuffUp(IPlayerCharacter player, uint actionId)
	{
		if (!mitigationStatuses.TryGetValue(actionId, out uint[] value))
		{
			return false;
		}
		uint[] array = value;
		foreach (uint statusId in array)
		{
			if (StatusUp(player, statusId))
			{
				return true;
			}
		}
		return false;
	}

	private static bool StatusUp(IPlayerCharacter player, uint statusId)
	{
		StatusList statusList = player.StatusList;
		for (int i = 0; i < statusList.Length; i++)
		{
			IStatus status = statusList[i];
			if (status != null && status.StatusId == statusId)
			{
				return true;
			}
		}
		return false;
	}

	private static string ActionName(uint actionId)
	{
		if (!Svc.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(actionId, out var row))
		{
			return $"action {actionId}";
		}
		return row.Name.ExtractText();
	}
}
