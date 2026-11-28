using System;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Game;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.DalamudServices;

namespace ShiroAutoTreasureMaps.Core.Treasure;

internal static class SpotActions
{
	public static void PrintHeld(TreasureCatalog catalog)
	{
		HeldSpotState state = HeldSpot.Read(catalog, out var held, out var tier, out var spot);
		LogReadings(catalog);
		if (Report(state, in held))
		{
			string text = MapCoordinates.Format(spot.MapCoordinates.X);
			string text2 = MapCoordinates.Format(spot.MapCoordinates.Y);
			RunLog.Info($"Spot: {tier.Name} (rank {held.Rank}, spot {held.SpotIndex}, read through {held.Source}) in {spot.ZoneName} (territory {spot.TerritoryId}, map {spot.MapId}), Level {spot.LevelId} at {spot.Position}, map X {text} Y {text2}, flying {(spot.FlyingUnlocked ? "unlocked" : "locked")}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
			LogStandingOffset(in spot);
			Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatHeld, tier.Name, spot.ZoneName, text, text2));
		}
	}

	public static void Flag(TreasureCatalog catalog)
	{
		if (Report(HeldSpot.Read(catalog, out var held, out var tier, out var spot), in held))
		{
			if (!PlaceFlag(in tier, in spot))
			{
				Svc.Chat.PrintError("[ATM] " + Loc.T(L.Spot.ChatFlagFailed));
				return;
			}
			string arg = MapCoordinates.Format(spot.MapCoordinates.X);
			string arg2 = MapCoordinates.Format(spot.MapCoordinates.Y);
			Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatFlagged, spot.ZoneName, arg, arg2));
		}
	}

	public static bool PlaceFlag(in TreasureTier tier, in DigSpot spot)
	{
		bool flag = MapFlag.PlaceAndOpen(spot.TerritoryId, spot.MapId, spot.Position, tier.Name);
		if (flag)
		{
			RunLog.Info($"Spot: flagged the dig spot in {spot.ZoneName} (territory {spot.TerritoryId}, map {spot.MapId}) at {spot.Position}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
			return flag;
		}
		RunLog.Warning("Spot: the map agent is not available, so no flag was placed.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
		return flag;
	}

	public static void GoTo(TreasureCatalog catalog, bool runRunning)
	{
		if (Report(HeldSpot.Read(catalog, out var held, out var _, out var spot), in held))
		{
			AutoGoto.StartToSpot(in spot, runRunning);
		}
	}

	public static void ListTiers(TreasureCatalog catalog)
	{
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		for (int i = 0; i < tiers.Length; i++)
		{
			TreasureTier treasureTier = tiers[i];
			RunLog.Info($"Tier {treasureTier.Rank}: {treasureTier.Name}, {treasureTier.Expansion}, timeworn item {treasureTier.TimewornItemId}, key item {treasureTier.KeyItemId}, portal key {treasureTier.PortalKeyItemId}, party {treasureTier.MaxPartySize}, {treasureTier.SpotCount} spots, {(treasureTier.Tradable ? "tradable" : "untradable")}{(treasureTier.Undersea ? ", undersea" : string.Empty)}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
		}
		Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatTiers, tiers.Length));
	}

	private static void LogReadings(TreasureCatalog catalog)
	{
		string value = Describe(HeldMapReader.ReadNative());
		string value2 = Describe(HeldMapReader.ReadKeyItemSlot(catalog));
		RunLog.Info($"Spot: getters {(HeldMapReader.NativeAvailable ? "resolved" : "unresolved")}, getter read {value}, slot 123 holds item {HeldMapReader.KeyItemInSlot()}, fallback read {value2}.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
	}

	private static void LogStandingOffset(in DigSpot spot)
	{
		if (Svc.ClientState.TerritoryType == spot.TerritoryId)
		{
			IPlayerCharacter localPlayer = Svc.Objects.LocalPlayer;
			if (localPlayer != null)
			{
				Vector3 position = localPlayer.Position;
				RunLog.Info($"Spot: standing at {position}, {Vector3.Distance(position, spot.Position):F1}m from the Level point ({GroundDistance.Between(position, spot.Position):F1}m across, {position.Y - spot.Position.Y:F1}m above it).", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
			}
		}
	}

	private static string Describe(HeldMap? held)
	{
		if (held.HasValue)
		{
			HeldMap valueOrDefault = held.GetValueOrDefault();
			return $"rank {valueOrDefault.Rank} spot {valueOrDefault.SpotIndex}";
		}
		return "none";
	}

	private static bool Report(HeldSpotState state, in HeldMap held)
	{
		switch (state)
		{
		case HeldSpotState.Resolved:
			return true;
		case HeldSpotState.None:
			Svc.Chat.Print("[ATM] " + Loc.T(L.Spot.ChatNone));
			return false;
		default:
			RunLog.Warning($"Spot: rank {held.Rank} spot {held.SpotIndex} did not resolve to a known tier and Level point.", "C:\\Development\\FFXIV\\FFXIV-ShiroAutoTreasureMaps\\ShiroAutoTreasureMaps\\Core\\Treasure\\SpotActions.cs");
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Spot.ChatUnresolved, held.Rank, held.SpotIndex));
			return false;
		}
	}
}
