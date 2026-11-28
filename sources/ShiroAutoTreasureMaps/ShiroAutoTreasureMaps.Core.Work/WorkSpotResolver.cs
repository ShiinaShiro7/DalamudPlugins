using System;
using System.Collections.Generic;
using System.Numerics;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;
using ShiroAutoTreasureMaps.Core.Travel;

namespace ShiroAutoTreasureMaps.Core.Work;

/// <summary>
/// 把小队聊天里分享的挖掘点（territory + map + 原始坐标）解析为精确世界坐标。
/// 枚举 Level 表中同区域同地图的点位做容错匹配，并以 Level 行的精确坐标（含高度 Y）为准。
/// 地图链接的 RawX/RawY 单位存在两种可能（世界坐标×1000 或地图坐标×100），两种都尝试。
/// </summary>
internal static class WorkSpotResolver
{
	private const float WorldMatchTolerance = 20f;

	private const float MapMatchTolerance = 0.6f;

	private static readonly Dictionary<(uint Territory, uint Map), List<Vector3>> Cache = new();

	/// <summary>
	/// 由地图链接原始坐标解析挖掘点世界坐标；匹配失败返回 null（调用方不行动）。
	/// </summary>
	public static Vector3? Resolve(uint territoryId, uint mapId, int rawX, int rawY)
	{
		if (mapId == 0)
		{
			return null;
		}
		return NearestWorld(SpotsFor(territoryId, mapId), rawX / 1000f, rawY / 1000f, WorldMatchTolerance);
	}

	/// <summary>
	/// 由 W:x,y,z 世界坐标文本解析（在该区域所有 Level 点中找最近）。
	/// </summary>
	public static Vector3? ResolveWorld(uint territoryId, Vector3 world)
	{
		List<Vector3> spots = TerritorySpots(territoryId);
		return NearestWorld(spots, world.X, world.Z, WorldMatchTolerance);
	}

	private static Vector3? NearestWorld(List<Vector3> spots, float wx, float wz, float tolerance)
	{
		Vector3? best = null;
		float bestDist = float.MaxValue;
		float tolSq = tolerance * tolerance;
		foreach (Vector3 spot in spots)
		{
			float dx = spot.X - wx;
			float dz = spot.Z - wz;
			float dist = dx * dx + dz * dz;
			if (dist <= tolSq && dist < bestDist)
			{
				bestDist = dist;
				best = spot;
			}
		}
		return best;
	}

	private static Vector3? NearestMap(List<Vector3> spots, uint mapId, float mapX, float mapY)
	{
		Vector3? best = null;
		float bestDist = float.MaxValue;
		foreach (Vector3 spot in spots)
		{
			if (!MapCoordinates.TryToMap(mapId, spot, out Vector2 mc))
			{
				continue;
			}
			float dx = mc.X - mapX;
			float dy = mc.Y - mapY;
			float dist = dx * dx + dy * dy;
			if (dist <= MapMatchTolerance * MapMatchTolerance && dist < bestDist)
			{
				bestDist = dist;
				best = spot;
			}
		}
		return best;
	}

	private static List<Vector3> TerritorySpots(uint territoryId)
	{
		var list = new List<Vector3>();
		try
		{
			foreach (Level row in Svc.Data.GetExcelSheet<Level>())
			{
				if (row.Territory.RowId == territoryId)
				{
					list.Add(new Vector3(row.X, row.Y, row.Z));
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private static List<Vector3> SpotsFor(uint territoryId, uint mapId)
	{
		if (Cache.TryGetValue((territoryId, mapId), out List<Vector3>? cached))
		{
			return cached;
		}
		var list = new List<Vector3>();
		try
		{
			foreach (Level row in Svc.Data.GetExcelSheet<Level>())
			{
				if (row.Territory.RowId == territoryId && row.Map.RowId == mapId)
				{
					list.Add(new Vector3(row.X, row.Y, row.Z));
				}
			}
		}
		catch
		{
		}
		Cache[(territoryId, mapId)] = list;
		return list;
	}
}
