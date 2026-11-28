using System;
using System.Collections.Generic;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class BreakCities
{
	private const uint TuliyollalTerritoryId = 1185u;

	private const uint SolutionNineTerritoryId = 1186u;

	private const uint LimsaLominsaLowerDecksTerritoryId = 129u;

	private const uint NewGridaniaTerritoryId = 132u;

	private static readonly BreakCity[] all = new BreakCity[4]
	{
		new BreakCity(1185u, ExpansionKind.DT),
		new BreakCity(1186u, ExpansionKind.DT),
		new BreakCity(129u, ExpansionKind.ARR),
		new BreakCity(132u, ExpansionKind.ARR)
	};

	public static ReadOnlySpan<BreakCity> All => all;

	public static bool Contains(uint territoryId)
	{
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i].TerritoryId == territoryId)
			{
				return true;
			}
		}
		return false;
	}

	public static HashSet<uint> NewDefaultSelection()
	{
		HashSet<uint> hashSet = new HashSet<uint>(all.Length);
		for (int i = 0; i < all.Length; i++)
		{
			hashSet.Add(all[i].TerritoryId);
		}
		return hashSet;
	}
}
