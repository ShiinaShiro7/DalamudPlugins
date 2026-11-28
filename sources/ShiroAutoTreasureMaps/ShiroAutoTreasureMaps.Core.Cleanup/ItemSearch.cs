using System;
using System.Collections.Generic;
using System.Globalization;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Cleanup;

internal static class ItemSearch
{
	private static uint[] ids = Array.Empty<uint>();

	private static string[] names = Array.Empty<string>();

	private static bool loaded;

	public static int Find(string query, List<uint> destination, int max)
	{
		destination.Clear();
		query = query.Trim();
		if (query.Length == 0)
		{
			return 0;
		}
		EnsureLoaded();
		if (uint.TryParse(query, NumberStyles.None, CultureInfo.InvariantCulture, out var result))
		{
			if (Array.IndexOf(ids, result) >= 0)
			{
				destination.Add(result);
				return 1;
			}
			return 0;
		}
		int num = 0;
		for (int i = 0; i < names.Length; i++)
		{
			if (names[i].Contains(query, StringComparison.OrdinalIgnoreCase))
			{
				num++;
				if (destination.Count < max)
				{
					destination.Add(ids[i]);
				}
			}
		}
		return num;
	}

	private static void EnsureLoaded()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		List<uint> list = new List<uint>();
		List<string> list2 = new List<string>();
		foreach (Item item in Svc.Data.GetExcelSheet<Item>())
		{
			if (!item.IsIndisposable)
			{
				string text = item.Name.ExtractText();
				if (!string.IsNullOrWhiteSpace(text))
				{
					list.Add(item.RowId);
					list2.Add(text);
				}
			}
		}
		ids = list.ToArray();
		names = list2.ToArray();
	}
}
