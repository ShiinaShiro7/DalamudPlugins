using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using ECommons.GameFunctions;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonField
{
	public const float RoomMeters = 100f;

	private const float GateWallMeters = 60f;

	private const float EnemyMeters = 45f;

	private const float SilverSackWeight = 9f;

	private const float SackMovedMeters = 1f;

	private const uint FirstLureChoice = 2013872u;

	private const uint LastLureChoice = 2013881u;

	private const uint LureCardObject = 2007457u;

	private const int LureCardFaceOffset = 434;

	private const int LureCardFaceShift = 3;

	private const float LureCardSideMeters = 1.5f;

	private const float LureCardMeters = 3.5f;

	public static Vector3 PlayerPosition => Svc.Objects.LocalPlayer?.Position ?? Vector3.Zero;

	public static IGameObject? NearestCoffer(DungeonInProgress dungeon, int maxInteractions)
	{
		Vector3 playerPosition = PlayerPosition;
		IGameObject result = null;
		float num = 10000f;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && IsCoffer(dungeon.Profile, gameObject) && dungeon.CofferInteractions(gameObject.GameObjectId) < maxInteractions)
			{
				float num2 = Vector3.DistanceSquared(playerPosition, gameObject.Position);
				if (num2 < num)
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static bool SackMoved(IGameObject sack, Vector3 from)
	{
		return Vector3.DistanceSquared(sack.Position, from) > 1f;
	}

	public static IGameObject? NextSack(DungeonProfile profile, IReadOnlyDictionary<ulong, Vector3>? skipped = null, bool requireTargetable = true, Func<Vector3, bool>? reject = null)
	{
		if (!profile.HasSacks)
		{
			return null;
		}
		Vector3 playerPosition = PlayerPosition;
		IGameObject result = null;
		float num = float.MaxValue;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && (!requireTargetable || gameObject.IsTargetable) && (skipped == null || !skipped.TryGetValue(gameObject.GameObjectId, out var value) || SackMoved(gameObject, value)) && (reject == null || !reject(gameObject.Position)))
			{
				float num2;
				if (profile.IsGoldSack(gameObject.BaseId))
				{
					num2 = 1f;
				}
				else
				{
					num2 = (profile.IsSilverSack(gameObject.BaseId) ? 9f : 0f);
				}
				float num3 = Vector3.DistanceSquared(playerPosition, gameObject.Position);
				if (num2 != 0f && !(num3 > 10000f) && num3 * num2 < num)
				{
					num = num3 * num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static bool IsCoffer(DungeonProfile profile, IGameObject candidate)
	{
		return candidate.ObjectKind switch
		{
			Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj => profile.IsCoffer(candidate.BaseId), 
			Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure => !Faded(candidate), 
			_ => false, 
		};
	}

	public static bool AnyAdvanceObject(DungeonProfile profile)
	{
		Vector3 playerPosition = PlayerPosition;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && profile.IsAdvance(gameObject.BaseId) && Vector3.DistanceSquared(playerPosition, gameObject.Position) <= 10000f)
			{
				return true;
			}
		}
		return false;
	}

	public static List<IGameObject> AdvanceObjects(DungeonProfile profile)
	{
		Vector3 from = PlayerPosition;
		List<IGameObject> list = new List<IGameObject>(4);
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && profile.IsAdvance(gameObject.BaseId) && Vector3.DistanceSquared(from, gameObject.Position) <= 10000f)
			{
				list.Add(gameObject);
			}
		}
		if (list.Count <= 1)
		{
			return list;
		}
		list.Sort((IGameObject left, IGameObject right) => Vector3.DistanceSquared(from, left.Position).CompareTo(Vector3.DistanceSquared(from, right.Position)));
		Vector3 anchor = list[0].Position;
		list.RemoveAll((IGameObject candidate) => Vector3.Distance(anchor, candidate.Position) > 60f);
		return list;
	}

	public static List<IGameObject> LeftToRight(List<IGameObject> gates)
	{
		if (gates.Count <= 1)
		{
			return gates;
		}
		Vector3 centre = Vector3.Zero;
		for (int i = 0; i < gates.Count; i++)
		{
			centre += gates[i].Position;
		}
		centre /= (float)gates.Count;
		Vector3 value = centre - PlayerPosition;
		value.Y = 0f;
		if (value.LengthSquared() < 0.01f)
		{
			value = new Vector3(0f, 0f, -1f);
		}
		value = Vector3.Normalize(value);
		Vector3 right = new Vector3(0f - value.Z, 0f, value.X);
		List<IGameObject> list = new List<IGameObject>(gates);
		list.Sort((IGameObject first, IGameObject second) => Vector3.Dot(first.Position - centre, right).CompareTo(Vector3.Dot(second.Position - centre, right)));
		return list;
	}

	public static IGameObject? NearestTransit(DungeonProfile profile, Vector3 around, float withinMeters, IReadOnlySet<ulong> before)
	{
		IGameObject result = null;
		float num = withinMeters * withinMeters;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && (profile.IsTransit(gameObject.BaseId) || (profile.TransitBaseIds.Length == 0 && !before.Contains(gameObject.GameObjectId) && !profile.IsAdvance(gameObject.BaseId) && !profile.IsCoffer(gameObject.BaseId))))
			{
				float num2 = Vector3.DistanceSquared(around, gameObject.Position);
				if (num2 < num)
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static List<IGameObject> WorkAdvanceObjects(DungeonProfile profile)
	{
		Vector3 from = PlayerPosition;
		List<IGameObject> list = new List<IGameObject>(8);
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && profile.IsAdvance(gameObject.BaseId) && Vector3.DistanceSquared(from, gameObject.Position) <= 10000f)
			{
				list.Add(gameObject);
			}
		}
		return list;
	}

	public static IGameObject? NearestWorkCoffer(DungeonProfile profile, float withinMeters)
	{
		Vector3 playerPosition = PlayerPosition;
		IGameObject result = null;
		float num = withinMeters * withinMeters;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && IsCoffer(profile, gameObject))
			{
				float num2 = Vector3.DistanceSquared(playerPosition, gameObject.Position);
				if (num2 < num)
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static bool LureGuessPending()
	{
		foreach (IGameObject @object in Svc.Objects)
		{
			if (IsLureChoice(@object) && @object.IsTargetable)
			{
				return true;
			}
		}
		return false;
	}

	public static IGameObject? LureChoice(bool high)
	{
		return FindLureChoice(high, targetableOnly: true);
	}

	public static int? LureShownCard(out int raw)
	{
		raw = 0;
		if (!LureGuessPending())
		{
			return null;
		}
		return LureCardFace(left: true, out raw);
	}

	public unsafe static int? LureCardFace(bool left, out int raw)
	{
		raw = 0;
		IGameObject gameObject = FindLureChoice(high: true, targetableOnly: false);
		if (gameObject != null)
		{
			IGameObject gameObject2 = FindLureChoice(high: false, targetableOnly: false);
			if (gameObject2 != null)
			{
				Vector3 vector = (gameObject.Position + gameObject2.Position) / 2f;
				Vector3 value = gameObject2.Position - gameObject.Position;
				if (value.LengthSquared() < float.Epsilon)
				{
					return null;
				}
				value = Vector3.Normalize(value);
				foreach (IGameObject @object in Svc.Objects)
				{
					if (@object.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && @object.BaseId == 2007457 && @object.Address != 0 && !(Vector3.Distance(vector, @object.Position) > 3.5f))
					{
						float num = Vector3.Dot(@object.Position - vector, value);
						if (!(left ? (num > -1.5f) : (num < 1.5f)))
						{
							raw = *(ushort*)(@object.Address + 434);
							return FaceOf(raw);
						}
					}
				}
				return null;
			}
		}
		return null;
	}

	private static IGameObject? FindLureChoice(bool high, bool targetableOnly)
	{
		foreach (IGameObject @object in Svc.Objects)
		{
			if (IsLureChoice(@object) && (!targetableOnly || @object.IsTargetable) && @object.BaseId % 2 == 0 == high)
			{
				return @object;
			}
		}
		return null;
	}

	private static int? FaceOf(int mask)
	{
		if (mask == 0 || (mask & (mask - 1)) != 0)
		{
			return null;
		}
		int num = BitOperations.TrailingZeroCount(mask) - 3;
		if (num < 1 || num > 9)
		{
			return null;
		}
		return num;
	}

	private static bool IsLureChoice(IGameObject candidate)
	{
		if (candidate.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj)
		{
			uint baseId = candidate.BaseId;
			if (baseId >= 2013872)
			{
				return baseId <= 2013881;
			}
			return false;
		}
		return false;
	}

	public static HashSet<ulong> EventObjectIds()
	{
		HashSet<ulong> hashSet = new HashSet<ulong>();
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj)
			{
				hashSet.Add(gameObject.GameObjectId);
			}
		}
		return hashSet;
	}

	public static IGameObject? NearestExit(DungeonProfile profile)
	{
		Vector3 playerPosition = PlayerPosition;
		IGameObject result = null;
		float num = float.MaxValue;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject != null && gameObject.IsTargetable && gameObject.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj && profile.IsExit(gameObject.BaseId))
			{
				float num2 = Vector3.DistanceSquared(playerPosition, gameObject.Position);
				if (num2 < num)
				{
					num = num2;
					result = gameObject;
				}
			}
		}
		return result;
	}

	public static IBattleNpc? NearestEnemy(DungeonProfile profile, bool mandragoras, out int count)
	{
		count = 0;
		Vector3 playerPosition = PlayerPosition;
		IBattleNpc result = null;
		float num = 2025f;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (!(gameObject is IBattleNpc { BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } battleNpc) || !gameObject.IsTargetable || gameObject.IsDead || battleNpc.CurrentHp == 0 || !battleNpc.IsHostile() || (!mandragoras && Unpulled(profile, battleNpc)))
			{
				continue;
			}
			float num2 = Vector3.DistanceSquared(playerPosition, battleNpc.Position);
			if (!(num2 > 2025f))
			{
				count++;
				if (num2 < num)
				{
					num = num2;
					result = battleNpc;
				}
			}
		}
		return result;
	}

	public static bool Unpulled(DungeonProfile profile, IBattleNpc npc)
	{
		if (profile.MandragoraOrder(npc.NameId) >= 0)
		{
			return (npc.StatusFlags & StatusFlags.InCombat) == 0;
		}
		return false;
	}

	public static bool UnpulledMandragora(DungeonProfile profile)
	{
		if (profile.MandragoraNameIds.Length == 0)
		{
			return false;
		}
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject is IBattleNpc { BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } battleNpc && gameObject.IsTargetable && !gameObject.IsDead && battleNpc.CurrentHp != 0 && Unpulled(profile, battleNpc))
			{
				return true;
			}
		}
		return false;
	}

	public static bool AnyMandragora(DungeonProfile profile)
	{
		if (profile.MandragoraNameIds.Length == 0)
		{
			return false;
		}
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject is IBattleNpc { BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } battleNpc && gameObject.IsTargetable && !gameObject.IsDead && battleNpc.CurrentHp != 0 && profile.MandragoraOrder(battleNpc.NameId) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public static IBattleNpc? NearestNonMandragora(DungeonProfile profile)
	{
		Vector3 playerPosition = PlayerPosition;
		IBattleNpc result = null;
		float num = 2025f;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (gameObject is IBattleNpc { BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } battleNpc && gameObject.IsTargetable && !gameObject.IsDead && battleNpc.CurrentHp != 0 && battleNpc.IsHostile() && profile.MandragoraOrder(battleNpc.NameId) < 0)
			{
				float num2 = Vector3.DistanceSquared(playerPosition, battleNpc.Position);
				if (num2 < num)
				{
					num = num2;
					result = battleNpc;
				}
			}
		}
		return result;
	}

	public static IBattleNpc? PriorityEnemy(DungeonProfile profile, bool bonusFirst, bool mandragorasInOrder)
	{
		if (!bonusFirst && !mandragorasInOrder && profile.FirstNameIds.Length == 0)
		{
			return null;
		}
		Vector3 playerPosition = PlayerPosition;
		IBattleNpc battleNpc = null;
		float num = 2025f;
		IBattleNpc battleNpc2 = null;
		int num2 = int.MaxValue;
		IBattleNpc battleNpc3 = null;
		float num3 = 2025f;
		IObjectTable objects = Svc.Objects;
		for (int i = 0; i < objects.Length; i++)
		{
			IGameObject gameObject = objects[i];
			if (!(gameObject is IBattleNpc { BattleNpcKind: Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant } battleNpc4) || !gameObject.IsTargetable || gameObject.IsDead || battleNpc4.CurrentHp == 0 || !battleNpc4.IsHostile())
			{
				continue;
			}
			float num4 = Vector3.DistanceSquared(playerPosition, battleNpc4.Position);
			if (num4 > 2025f)
			{
				continue;
			}
			if (bonusFirst && profile.IsBonus(battleNpc4.NameId) && num4 < num)
			{
				num = num4;
				battleNpc = battleNpc4;
				continue;
			}
			int num5 = (mandragorasInOrder ? profile.MandragoraOrder(battleNpc4.NameId) : (-1));
			if (num5 >= 0 && num5 < num2)
			{
				num2 = num5;
				battleNpc2 = battleNpc4;
			}
			else if (profile.IsFirst(battleNpc4.NameId) && num4 < num3)
			{
				num3 = num4;
				battleNpc3 = battleNpc4;
			}
		}
		return battleNpc ?? battleNpc2 ?? battleNpc3;
	}

	private unsafe static bool Faded(IGameObject coffer)
	{
		if (coffer.Address == 0)
		{
			return true;
		}
		FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure* address = (FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)coffer.Address;
		FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureState state = address->State;
		if (state - 4 > FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureState.Opening)
		{
			return (address->Flags & FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureFlags.FadedOut) != 0;
		}
		return true;
	}
}
