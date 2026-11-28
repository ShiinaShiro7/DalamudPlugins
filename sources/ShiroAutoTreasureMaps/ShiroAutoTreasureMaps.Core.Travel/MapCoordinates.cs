using System;
using System.Globalization;
using System.Numerics;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class MapCoordinates
{
	private const float MapTiles = 41f;

	private const float MapPixels = 2048f;

	private const float MapHalfPixels = 1024f;

	private const float PercentScale = 100f;

	private const float Tenths = 10f;

	public static bool TryToMap(uint mapId, Vector3 world, out Vector2 mapCoordinates)
	{
		mapCoordinates = default;
		Map? rowOrDefault = Svc.Data.GetExcelSheet<Map>().GetRowOrDefault(mapId);
		if (rowOrDefault.HasValue)
		{
			Map valueOrDefault = rowOrDefault.GetValueOrDefault();
			float num = (float)(int)valueOrDefault.SizeFactor / 100f;
			if (num <= 0f)
			{
				return false;
			}
			mapCoordinates = new Vector2(ToMap(world.X, num, valueOrDefault.OffsetX), ToMap(world.Z, num, valueOrDefault.OffsetY));
			if (float.IsFinite(mapCoordinates.X))
			{
				return float.IsFinite(mapCoordinates.Y);
			}
			return false;
		}
		return false;
	}

	public static string Format(float mapCoordinate)
	{
		return (MathF.Floor(mapCoordinate * 10f) / 10f).ToString("F1", CultureInfo.InvariantCulture);
	}

	private static float ToMap(float worldCoordinate, float scale, int offset)
	{
		return 41f / scale * (((worldCoordinate + (float)offset) * scale + 1024f) / 2048f) + 1f;
	}
}
