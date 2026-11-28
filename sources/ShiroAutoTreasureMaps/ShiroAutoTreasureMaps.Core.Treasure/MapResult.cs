using System;
using System.Collections.Immutable;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal readonly record struct MapResult(TreasureTier Tier, MapOutcome Outcome, MapRefusal Refusal, bool PortalSeen, int Gil, ImmutableArray<ItemGain> Items, TimeSpan Duration)
{
	public bool HasTier => Tier.Rank != 0;

	public int ItemCount => LootKinds.ItemCount(Items);

	public int Tomestones => LootKinds.TomestoneCount(Items);

	public static MapResult Refused(in TreasureTier tier, MapRefusal refusal)
	{
		return new MapResult(tier, MapOutcome.Refused, refusal, PortalSeen: false, 0, ImmutableArray<ItemGain>.Empty, TimeSpan.Zero);
	}
}
