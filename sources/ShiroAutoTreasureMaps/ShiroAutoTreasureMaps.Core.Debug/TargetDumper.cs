using ECommons.DalamudServices;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Core.Debug;

internal static class TargetDumper
{
	public unsafe static void Dump()
	{
		uint territoryType = Svc.ClientState.TerritoryType;
		string value = Svc.Data.GetExcelSheet<TerritoryType>()?.GetRowOrDefault(territoryType)?.PlaceName.Value.Name.ToString() ?? "?";
		Svc.Chat.Print($"{"[ATM]"} Territory: {territoryType} ({value})");
		GameObject* target = TargetSystem.Instance()->Target;
		if (target == null)
		{
			Svc.Chat.Print("[ATM] No target. Click an NPC or an object first, then re-run /atm target.");
			return;
		}
		uint baseId = target->BaseId;
		string nameString = target->NameString;
		string value2 = Svc.Data.GetExcelSheet<ENpcResident>()?.GetRowOrDefault(baseId)?.Singular.ToString() ?? nameString;
		Svc.Chat.Print($"{"[ATM]"} Target: BaseId={baseId}  Name=\"{value2}\"");
		RunLog.Info($"territory={territoryType} BaseId={baseId} name='{value2}'", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Debug\\TargetDumper.cs");
	}
}
