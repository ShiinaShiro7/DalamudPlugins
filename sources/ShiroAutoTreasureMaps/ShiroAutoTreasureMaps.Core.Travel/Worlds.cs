using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class Worlds
{
	public static uint Home => Svc.Objects.LocalPlayer?.HomeWorld.RowId ?? 0;

	public static string DataCenterOf(uint worldId)
	{
		return Svc.Data.GetExcelSheet<World>().GetRowOrDefault(worldId)?.DataCenter.ValueNullable?.Name.ExtractText() ?? string.Empty;
	}
}
