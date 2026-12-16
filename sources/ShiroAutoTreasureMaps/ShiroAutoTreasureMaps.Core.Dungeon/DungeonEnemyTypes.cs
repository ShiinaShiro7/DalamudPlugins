using System;
using Dalamud.Game.ClientState.Objects.Types;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal enum DungeonEnemyKind : byte
{
	Normal,
	FleeingBonus,
	CombatBonus,
	Mandragora
}

internal static class DungeonEnemyTypes
{
	private static readonly uint[] cenoteMandragoras = new uint[5] { 0x4300u, 0x4301u, 0x4302u, 0x4303u, 0x4304u };

	private static readonly uint[] vaultMandragoras = new uint[5] { 0x48B9u, 0x48BAu, 0x48BBu, 0x48BCu, 0x48BDu };

	private static readonly uint[] gymnasionMandragoras = new uint[5] { 0x3D4Fu, 0x3D50u, 0x3D51u, 0x3D52u, 0x3D53u };

	public static DungeonEnemyKind Of(DungeonProfile profile, IBattleNpc npc)
	{
		uint baseId = npc.BaseId;
		switch (profile.Key)
		{
		case "cenote-ja-ja-gural":
			if (baseId == 0x42FE)
			{
				return DungeonEnemyKind.FleeingBonus;
			}
			if (baseId == 0x42FF)
			{
				return DungeonEnemyKind.CombatBonus;
			}
			if (Array.IndexOf(cenoteMandragoras, baseId) >= 0)
			{
				return DungeonEnemyKind.Mandragora;
			}
			break;
		case "vault-oneiron":
			if (baseId == 0x48B7)
			{
				return DungeonEnemyKind.FleeingBonus;
			}
			if (baseId == 0x48B8)
			{
				return DungeonEnemyKind.CombatBonus;
			}
			if (Array.IndexOf(vaultMandragoras, baseId) >= 0)
			{
				return DungeonEnemyKind.Mandragora;
			}
			break;
		case "gymnasion-agonon":
			if (baseId == 0x3D4D)
			{
				return DungeonEnemyKind.FleeingBonus;
			}
			if (baseId == 0x3D4E)
			{
				return DungeonEnemyKind.CombatBonus;
			}
			if (Array.IndexOf(gymnasionMandragoras, baseId) >= 0)
			{
				return DungeonEnemyKind.Mandragora;
			}
			break;
		}
		if (profile.MandragoraOrder(npc.NameId) >= 0)
		{
			return DungeonEnemyKind.Mandragora;
		}
		if (profile.IsBonus(npc.NameId))
		{
			return DungeonEnemyKind.CombatBonus;
		}
		return DungeonEnemyKind.Normal;
	}

	public static int MandragoraOrder(DungeonProfile profile, IBattleNpc npc)
	{
		uint baseId = npc.BaseId;
		int num = profile.Key switch
		{
			"cenote-ja-ja-gural" => Array.IndexOf(cenoteMandragoras, baseId),
			"vault-oneiron" => Array.IndexOf(vaultMandragoras, baseId),
			"gymnasion-agonon" => Array.IndexOf(gymnasionMandragoras, baseId),
			_ => -1,
		};
		if (num >= 0)
		{
			return num;
		}
		return profile.MandragoraOrder(npc.NameId);
	}
}
