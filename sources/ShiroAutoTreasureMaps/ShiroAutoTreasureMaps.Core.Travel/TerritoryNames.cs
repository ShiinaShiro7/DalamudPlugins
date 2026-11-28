using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class TerritoryNames
{
	private static readonly Dictionary<uint, string> names = new Dictionary<uint, string>();

	public static string Of(uint territoryId)
	{
		if (names.TryGetValue(territoryId, out string value))
		{
			return value;
		}
		string text = Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.PlaceName.ValueNullable?.Name.ExtractText();
		string text2 = (string.IsNullOrWhiteSpace(text) ? $"territory {territoryId}" : text);
		names[territoryId] = GameGlyphs.Cover(text2);
		return text2;
	}
}
