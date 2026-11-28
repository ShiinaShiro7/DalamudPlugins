using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class Worlds
{
	public static uint Current => Svc.Objects.LocalPlayer?.CurrentWorld.RowId ?? 0;

	public static uint Home => Svc.Objects.LocalPlayer?.HomeWorld.RowId ?? 0;

	public static bool AwayFromHome
	{
		get
		{
			if (Current != 0 && Home != 0)
			{
				return Current != Home;
			}
			return false;
		}
	}

	public static string NameOf(uint worldId)
	{
		string text = Svc.Data.GetExcelSheet<World>().GetRowOrDefault(worldId)?.Name.ExtractText();
		if (!string.IsNullOrEmpty(text))
		{
			return GameGlyphs.Cover(text);
		}
		return $"world {worldId}";
	}

	public static string DataCenterOf(uint worldId)
	{
		return Svc.Data.GetExcelSheet<World>().GetRowOrDefault(worldId)?.DataCenter.ValueNullable?.Name.ExtractText() ?? string.Empty;
	}
}
