using System;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Market;

internal sealed record ItemListings(List<WorldListing> Listings, Dictionary<uint, long> WorldUploadTimes)
{
	private static readonly TimeSpan MaxUploadAge = TimeSpan.FromHours(12);

	public bool Fresh(uint worldId, DateTimeOffset now)
	{
		if (WorldUploadTimes.TryGetValue(worldId, out var value))
		{
			return now - DateTimeOffset.FromUnixTimeMilliseconds(value) <= MaxUploadAge;
		}
		return false;
	}
}
