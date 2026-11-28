namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class HeldSpot
{
	public static HeldSpotState Read(TreasureCatalog catalog, out HeldMap held, out TreasureTier tier, out DigSpot spot)
	{
		tier = default;
		spot = default;
		if (!HeldMapReader.TryRead(catalog, out held))
		{
			return HeldSpotState.None;
		}
		if (!catalog.TryGetByRank(held.Rank, out tier) || !DigSpotResolver.TryResolve(held.Rank, held.SpotIndex, out spot))
		{
			return HeldSpotState.Unresolved;
		}
		return HeldSpotState.Resolved;
	}
}
