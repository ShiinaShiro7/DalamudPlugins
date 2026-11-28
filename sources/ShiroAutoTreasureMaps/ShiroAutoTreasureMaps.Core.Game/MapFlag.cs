using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace ShiroAutoTreasureMaps.Core.Game;

internal static class MapFlag
{
	public unsafe static bool PlaceAndOpen(uint territoryId, uint mapId, Vector3 worldPosition, string windowTitle)
	{
		AgentMap* ptr = AgentMap.Instance();
		if (ptr == null)
		{
			return false;
		}
		ptr->SetFlagMapMarker(territoryId, mapId, worldPosition);
		ptr->OpenMap(mapId, territoryId, windowTitle);
		return true;
	}

	public unsafe static bool PlaceFlag(uint territoryId, uint mapId, Vector3 worldPosition)
	{
		AgentMap* ptr = AgentMap.Instance();
		if (ptr == null)
		{
			return false;
		}
		ptr->SetFlagMapMarker(territoryId, mapId, worldPosition);
		return true;
	}
}
