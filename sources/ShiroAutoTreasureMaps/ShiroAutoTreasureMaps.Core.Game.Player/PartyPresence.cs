using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Game.Player;

internal static class PartyPresence
{
	public static bool InParty()
	{
		if (Svc.Party.Length <= 1)
		{
			return Svc.Condition[ConditionFlag.ParticipatingInCrossWorldPartyOrAlliance];
		}
		return true;
	}

	public static bool AllInZone()
	{
		IPartyList party = Svc.Party;
		uint territoryType = Svc.ClientState.TerritoryType;
		for (int i = 0; i < party.Length; i++)
		{
			IPartyMember partyMember = party[i];
			if (partyMember != null && partyMember.Territory.RowId != territoryType)
			{
				return false;
			}
		}
		return true;
	}
}
