using System.Globalization;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class NotableLoot
{
	private const byte PlainRarity = 1;

	public static bool IsNotable(uint itemId)
	{
		Item? rowOrDefault = Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId);
		if (rowOrDefault.HasValue)
		{
			return rowOrDefault.GetValueOrDefault().Rarity > 1;
		}
		return false;
	}

	public static string Name(uint itemId)
	{
		string text = Svc.Data.GetExcelSheet<Item>().GetRowOrDefault(itemId)?.Name.ExtractText();
		if (!string.IsNullOrEmpty(text))
		{
			return GameGlyphs.Cover(text);
		}
		return itemId.ToString(CultureInfo.InvariantCulture);
	}
}
