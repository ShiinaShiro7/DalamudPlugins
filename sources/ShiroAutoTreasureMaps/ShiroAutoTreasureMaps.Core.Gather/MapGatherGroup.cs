using System.Collections.Immutable;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal readonly record struct MapGatherGroup(byte Level, ImmutableArray<uint> MapItemIds, MapGatherArea Miner, MapGatherArea Botanist)
{
	public MapGatherArea AreaFor(Gatherer gatherer)
	{
		if (gatherer != Gatherer.Miner)
		{
			return Botanist;
		}
		return Miner;
	}
}
