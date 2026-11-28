using System;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal static class DungeonRegistry
{
	private static readonly TreasureDungeonHandler[] handlers = new TreasureDungeonHandler[2]
	{
		new CenoteJaJaGuralHandler(),
		new VaultOneironHandler()
	};

	public static ReadOnlySpan<TreasureDungeonHandler> All => handlers;

	public static TreasureDungeonHandler? Find(uint territoryId)
	{
		for (int i = 0; i < handlers.Length; i++)
		{
			if (handlers[i].Profile.TerritoryId == territoryId)
			{
				return handlers[i];
			}
		}
		return null;
	}

	public static bool IsDungeon(uint territoryId)
	{
		return Find(territoryId) != null;
	}
}
