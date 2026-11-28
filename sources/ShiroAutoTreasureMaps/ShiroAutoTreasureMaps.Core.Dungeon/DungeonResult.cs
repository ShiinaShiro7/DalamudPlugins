using System;
using System.Collections.Immutable;
using ShiroAutoTreasureMaps.Core.Treasure;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

internal readonly record struct DungeonResult(DungeonProfile Profile, DungeonOutcome Outcome, int Round, int Gil, ImmutableArray<ItemGain> Items, TimeSpan Duration)
{
	public int ItemCount => LootKinds.ItemCount(Items);

	public int Tomestones => LootKinds.TomestoneCount(Items);
}
