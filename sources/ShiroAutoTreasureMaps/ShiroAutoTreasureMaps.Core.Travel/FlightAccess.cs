using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Travel;

internal static class FlightAccess
{
	private static readonly Dictionary<uint, uint> completionFlagSetByTerritory = new Dictionary<uint, uint>();

	public unsafe static bool IsAvailableIn(uint territoryId)
	{
		if (Svc.Condition[ConditionFlag.Mounted] && Svc.ClientState.TerritoryType == territoryId)
		{
			return Control.CanFly;
		}
		uint num = CompletionFlagSetOf(territoryId);
		if (num == 0)
		{
			return false;
		}
		PlayerState* ptr = PlayerState.Instance();
		if (ptr != null)
		{
			return ptr->IsAetherCurrentZoneComplete(num);
		}
		return false;
	}

	private static uint CompletionFlagSetOf(uint territoryId)
	{
		if (completionFlagSetByTerritory.TryGetValue(territoryId, out var value))
		{
			return value;
		}
		uint num = Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.AetherCurrentCompFlgSet.RowId ?? 0;
		completionFlagSetByTerritory[territoryId] = num;
		return num;
	}
}
