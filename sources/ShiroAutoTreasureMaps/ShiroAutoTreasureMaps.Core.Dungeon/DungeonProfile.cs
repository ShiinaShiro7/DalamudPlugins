using System;
using System.Numerics;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal sealed record DungeonProfile(string Key, uint MapItemId, uint TerritoryId, uint ContentFinderConditionId, DungeonKind Kind, byte Rounds, uint[] CofferBaseIds, uint[] AdvanceBaseIds, uint[] TransitBaseIds, GateCircle[] GateCircles, uint[] ExitBaseIds, uint[] BonusNameIds, uint[] MandragoraNameIds, uint[] FirstNameIds, uint[] GoldSackBaseIds, uint[] SilverSackBaseIds, bool Verified)
{
	public bool HasSacks
	{
		get
		{
			if (GoldSackBaseIds.Length == 0)
			{
				return SilverSackBaseIds.Length != 0;
			}
			return true;
		}
	}

	public bool IsCoffer(uint baseId)
	{
		return Array.IndexOf(CofferBaseIds, baseId) >= 0;
	}

	public bool IsAdvance(uint baseId)
	{
		return Array.IndexOf(AdvanceBaseIds, baseId) >= 0;
	}

	public bool IsTransit(uint baseId)
	{
		return Array.IndexOf(TransitBaseIds, baseId) >= 0;
	}

	public Vector3? CircleBehind(uint gateBaseId)
	{
		for (int i = 0; i < GateCircles.Length; i++)
		{
			if (GateCircles[i].GateBaseId == gateBaseId)
			{
				return GateCircles[i].At;
			}
		}
		return null;
	}

	public bool IsExit(uint baseId)
	{
		return Array.IndexOf(ExitBaseIds, baseId) >= 0;
	}

	public bool IsBonus(uint nameId)
	{
		return Array.IndexOf(BonusNameIds, nameId) >= 0;
	}

	public bool IsFirst(uint nameId)
	{
		return Array.IndexOf(FirstNameIds, nameId) >= 0;
	}

	public bool IsGoldSack(uint baseId)
	{
		return Array.IndexOf(GoldSackBaseIds, baseId) >= 0;
	}

	public bool IsSilverSack(uint baseId)
	{
		return Array.IndexOf(SilverSackBaseIds, baseId) >= 0;
	}

	public int MandragoraOrder(uint nameId)
	{
		return Array.IndexOf(MandragoraNameIds, nameId);
	}
}
