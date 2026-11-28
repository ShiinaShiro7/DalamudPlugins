using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class TreasureGuards
{
	private const uint OwnGuardIcon = 60094u;

	private const uint OwnGuardIconAlternate = 60096u;

	public static GuardSurvey Survey(Vector3 around, float withinMeters)
	{
		IObjectTable objects = Svc.Objects;
		Vector3 value = Svc.Objects.LocalPlayer?.Position ?? around;
		float num = withinMeters * withinMeters;
		int num2 = 0;
		int num3 = 0;
		IBattleNpc nearest = null;
		float num4 = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			if (!(objects[i] is IBattleNpc battleNpc) || !IsLiveCombatant(battleNpc) || Vector3.DistanceSquared(around, battleNpc.Position) > num)
			{
				continue;
			}
			if (!IsOurs(battleNpc))
			{
				if (IsHuntGuard(battleNpc))
				{
					num3++;
				}
				continue;
			}
			num2++;
			float num5 = Vector3.DistanceSquared(value, battleNpc.Position);
			if (battleNpc.IsTargetable && num5 < num4)
			{
				num4 = num5;
				nearest = battleNpc;
			}
		}
		return new GuardSurvey(num2, num3, nearest);
	}

	public unsafe static bool IsOurs(IGameObject gameObject)
	{
		if (!IsHuntGuard(gameObject))
		{
			return false;
		}
		uint namePlateIconId = ((GameObject*)gameObject.Address)->NamePlateIconId;
		if (namePlateIconId == 60094 || namePlateIconId == 60096)
		{
			return true;
		}
		return false;
	}

	internal unsafe static bool IsHuntGuard(IGameObject gameObject)
	{
		if (gameObject.Address != 0)
		{
			return ((GameObject*)gameObject.Address)->EventId.ContentId == EventHandlerContent.TreasureHuntDirector;
		}
		return false;
	}

	public static IBattleNpc? NearestHuntGuard(Vector3 around, float withinMeters, out int count)
	{
		IObjectTable objects = Svc.Objects;
		Vector3 value = Svc.Objects.LocalPlayer?.Position ?? around;
		float num = withinMeters * withinMeters;
		int found = 0;
		IBattleNpc? result = null;
		float num2 = float.MaxValue;
		for (int i = 0; i < objects.Length; i++)
		{
			if (!(objects[i] is IBattleNpc battleNpc) || !IsLiveCombatant(battleNpc) || !battleNpc.IsTargetable || !IsHuntGuard(battleNpc))
			{
				continue;
			}
			if (Vector3.DistanceSquared(around, battleNpc.Position) > num)
			{
				continue;
			}
			found++;
			float num3 = Vector3.DistanceSquared(value, battleNpc.Position);
			if (num3 < num2)
			{
				num2 = num3;
				result = battleNpc;
			}
		}
		count = found;
		return result;
	}

	private static bool IsLiveCombatant(IBattleNpc npc)
	{
		if (npc.BattleNpcKind == Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Combatant && !npc.IsDead)
		{
			return npc.CurrentHp != 0;
		}
		return false;
	}
}
