using System.Numerics;
using ShiroAutoTreasureMaps.Core.Travel;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class DigSpotResolver
{
	private static bool cacheFilled;

	private static byte cachedRank;

	private static ushort cachedSpotIndex;

	private static bool cachedResolved;

	private static DigSpot cachedSpot;

	public static bool TryResolve(byte rank, ushort spotIndex, out DigSpot spot)
	{
		if (!cacheFilled || cachedRank != rank || cachedSpotIndex != spotIndex)
		{
			cachedResolved = TryResolveFromSheets(rank, spotIndex, out cachedSpot);
			cachedRank = rank;
			cachedSpotIndex = spotIndex;
			cacheFilled = true;
		}
		if (!cachedResolved)
		{
			spot = default;
			return false;
		}
		spot = cachedSpot with
		{
			FlyingUnlocked = FlightAccess.IsAvailableIn(cachedSpot.TerritoryId)
		};
		return true;
	}

	private static bool TryResolveFromSheets(byte rank, ushort spotIndex, out DigSpot spot)
	{
		spot = default;
		TreasureSpot? subrowOrDefault = Svc.Data.GetSubrowExcelSheet<TreasureSpot>().GetSubrowOrDefault(rank, spotIndex);
		if (subrowOrDefault.HasValue)
		{
			TreasureSpot valueOrDefault = subrowOrDefault.GetValueOrDefault();
			if (valueOrDefault.Location.RowId != 0)
			{
				Level? valueNullable = valueOrDefault.Location.ValueNullable;
				if (valueNullable.HasValue)
				{
					Level valueOrDefault2 = valueNullable.GetValueOrDefault();
					uint rowId = valueOrDefault2.Territory.RowId;
					uint rowId2 = valueOrDefault2.Map.RowId;
					Vector3 vector = new Vector3(valueOrDefault2.X, valueOrDefault2.Y, valueOrDefault2.Z);
					if (rowId == 0 || !MapCoordinates.TryToMap(rowId2, vector, out var mapCoordinates))
					{
						return false;
					}
					spot = new DigSpot(TerritoryNames.Of(rowId), vector, mapCoordinates, valueOrDefault2.RowId, rowId, rowId2, spotIndex, rank, FlyingUnlocked: false);
					return true;
				}
			}
			return false;
		}
		return false;
	}
}
