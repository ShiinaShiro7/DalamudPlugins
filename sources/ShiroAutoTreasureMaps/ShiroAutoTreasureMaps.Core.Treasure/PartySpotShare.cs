using System;
using ShiroAutoTreasureMaps.Core.Game;
using ShiroAutoTreasureMaps.Core.Localization;
using ECommons.Automation;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class PartySpotShare
{
	public static void ShareHeld(TreasureCatalog catalog)
	{
		HeldSpotState state = HeldSpot.Read(catalog, out var held, out var tier, out var spot);
		switch (state)
		{
		case HeldSpotState.Resolved:
			Share(in tier, in spot);
			return;
		case HeldSpotState.None:
			Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatNone));
			return;
		default:
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Spot.ChatUnresolved, held.Rank, held.SpotIndex));
			return;
		}
	}

	public static void Share(in TreasureTier tier, in DigSpot spot)
	{
		if (Svc.Party.Length <= 1)
		{
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Spot.ChatShareNotInParty));
			return;
		}
		try
		{
			if (!MapFlag.PlaceFlag(spot.TerritoryId, spot.MapId, spot.Position))
			{
				RunLog.Warning("Spot: could not place the map flag for the dig spot; the <flag> chat link may point at a stale marker.");
			}
			Chat.SendMessageUnsafe(System.Text.Encoding.UTF8.GetBytes("/p <flag>"));
			RunLog.Info($"Spot: shared the {tier.Name} dig spot in {spot.ZoneName} (territory {spot.TerritoryId}, map {spot.MapId}) to party chat.");
			Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatShared, tier.Name, spot.ZoneName));
		}
		catch (Exception exception)
		{
			RunLog.Warning(exception, "Spot: sending the dig spot to party chat threw.");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Spot.ChatShareFailed));
		}
	}
}
