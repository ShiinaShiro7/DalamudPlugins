using System;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class MapSettings
{
	private const string TierRowId = "##atm_maps_tier_row";

	private const string TierToggleId = "##atm_maps_tier";

	private static readonly MapOrder[] orders = new MapOrder[2]
	{
		MapOrder.HighestFirst,
		MapOrder.LowestFirst
	};

	private static readonly LocString[] OrderNames = new LocString[2]
	{
		L.Maps.OrderHighestName,
		L.Maps.OrderLowestName
	};

	private static readonly LocString[] OrderDetails = new LocString[2]
	{
		L.Maps.OrderHighestDetail,
		L.Maps.OrderLowestDetail
	};

	private static readonly string[] orderLabels = new string[OrderNames.Length];

	private static readonly LootRoll[] rolls = new LootRoll[4]
	{
		LootRoll.Need,
		LootRoll.Greed,
		LootRoll.Pass,
		LootRoll.Manual
	};

	private static readonly LocString[] RollNames = new LocString[4]
	{
		L.MapRun.RollNeedName,
		L.MapRun.RollGreedName,
		L.MapRun.RollPassName,
		L.MapRun.RollManualName
	};

	private static readonly LocString[] RollDetails = new LocString[4]
	{
		L.MapRun.RollNeedDetail,
		L.MapRun.RollGreedDetail,
		L.MapRun.RollPassDetail,
		L.MapRun.RollManualDetail
	};

	private static readonly string[] rollLabels = new string[RollNames.Length];

	private static readonly ExpansionKind[] expansions = new ExpansionKind[6]
	{
		ExpansionKind.ARR,
		ExpansionKind.HW,
		ExpansionKind.SB,
		ExpansionKind.ShB,
		ExpansionKind.EW,
		ExpansionKind.DT
	};

	public static void Draw(Configuration configuration, TreasureCatalog catalog)
	{
		DrawOrderGroup(configuration);
		DrawLootGroup(configuration);
		DrawSaddlebagGroup(configuration);
		DailyMapSettings.Draw(configuration);
		DrawMysteriousGroup(configuration);
		DrawPartyGroup(configuration);
		MarketSettings.Draw(configuration, catalog);
		DrawTiersIntro();
		for (int i = 0; i < expansions.Length; i++)
		{
			DrawExpansionGroup(configuration, catalog, expansions[i]);
		}
	}

	private static void DrawOrderGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Maps.Order)))
		{
			SettingsControls.Translate(OrderNames, orderLabels);
			int selected = Math.Max(0, Array.IndexOf(orders, configuration.MapOrder));
			if (SettingsControls.ComboRow(Loc.T(L.Maps.OrderLabel), Loc.T(OrderDetails[selected]), Loc.T(L.Maps.OrderHelp), "##atm_maps_order", ref selected, orderLabels))
			{
				configuration.MapOrder = orders[selected];
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawLootGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.MapRun.Loot)))
		{
			SettingsControls.Translate(RollNames, rollLabels);
			bool workActive = Plugin.Instance.Controller.WorkModeActive;
			int selected = Math.Max(0, Array.IndexOf(rolls, configuration.LootRoll));
			ImGui.BeginDisabled(workActive);
			if (SettingsControls.ComboRow(Loc.T(L.MapRun.Roll), Loc.T(RollDetails[selected]), Loc.T(L.MapRun.RollHelp), "##atm_maps_roll", ref selected, rollLabels))
			{
				configuration.LootRoll = rolls[selected];
				configuration.SaveDebounced();
			}
			ImGui.EndDisabled();
			int workSelected = Math.Max(0, Array.IndexOf(rolls, configuration.WorkLootRoll));
			if (SettingsControls.ComboRow(Loc.T(L.Work.Roll), Loc.T(RollDetails[workSelected]), Loc.T(L.Work.RollHelp), "##atm_maps_work_roll", ref workSelected, rollLabels))
			{
				configuration.WorkLootRoll = rolls[workSelected];
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawSaddlebagGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Maps.SaddlebagGroup)))
		{
			bool value = configuration.SaddlebagMaps;
			if (SettingsControls.ToggleRow(Loc.T(L.Maps.SaddlebagLabel), Loc.T(L.Maps.SaddlebagHelp), "##atm_maps_saddlebag", ref value))
			{
				configuration.SaddlebagMaps = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawMysteriousGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Maps.MysteriousGroup)))
		{
			bool value = configuration.BuyMysteriousMaps;
			if (SettingsControls.ToggleRow(Loc.T(L.Maps.MysteriousLabel), Loc.T(L.Maps.MysteriousHelp), "##atm_maps_mysterious", ref value))
			{
				configuration.BuyMysteriousMaps = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawPartyGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Maps.PartyGroup)))
		{
			bool value = configuration.ShareDigSpotWithParty;
			if (SettingsControls.ToggleRow(Loc.T(L.Maps.ShareSpotLabel), Loc.T(L.Maps.ShareSpotHelp), "##atm_maps_share_spot", ref value))
			{
				configuration.ShareDigSpotWithParty = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawTiersIntro()
	{
		if (Gw.BeginSection(Loc.T(L.Maps.Tiers)))
		{
			SettingsControls.Note(Loc.T(L.Maps.TiersNote));
			SettingsControls.Note(Loc.T(L.Maps.FullPartyNote), Styling.AccentAmberSoft);
			SettingsControls.Note(Loc.T(L.Maps.UnderseaNote), Styling.AccentBlueSoft);
		}
		Gw.EndSection();
	}

	private static void DrawExpansionGroup(Configuration configuration, TreasureCatalog catalog, ExpansionKind expansion)
	{
		ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
		if (!AnyTierIn(tiers, expansion))
		{
			return;
		}
		if (Gw.BeginSection(ExpansionLabels.Name(expansion)))
		{
			for (int i = 0; i < tiers.Length; i++)
			{
				if (tiers[i].Expansion == expansion)
				{
					DrawTierRow(configuration, in tiers[i]);
				}
			}
		}
		Gw.EndSection();
	}

	private static void DrawTierRow(Configuration configuration, in TreasureTier tier)
	{
		ImGui.PushID((nint)tier.Rank);
		TierRow.Begin(tier.Name, "##atm_maps_tier_row", tier.TimewornItemId, PatchBadge.Label(tier.Patch));
		string text = Loc.T(HelpFor(in tier));
		if (tier.Undersea)
		{
			TierRow.TrailingBadge(Loc.T(L.Maps.UnderseaBadge), Styling.AccentBlue);
			TierRow.Lock(text);
		}
		else
		{
			if (tier.TunedForFullParty)
			{
				TierRow.TrailingBadge(Loc.T(L.Maps.FullPartyBadge), Styling.AccentAmber);
			}
			bool value = MapTierRules.IsEnabled(configuration, in tier);
			if (Gw.Toggle(ref value, "##atm_maps_tier"))
			{
				MapTierRules.SetEnabled(configuration, in tier, value);
			}
			Gw.Tooltip(text);
		}
		Gw.EndRow();
		ImGui.PopID();
	}

	private static LocString HelpFor(in TreasureTier tier)
	{
		if (tier.Undersea)
		{
			return L.Maps.UnderseaHelp;
		}
		if (!tier.TunedForFullParty)
		{
			return L.Maps.SoloHelp;
		}
		return L.Maps.FullPartyHelp;
	}

	private static bool AnyTierIn(ReadOnlySpan<TreasureTier> tiers, ExpansionKind expansion)
	{
		for (int i = 0; i < tiers.Length; i++)
		{
			if (tiers[i].Expansion == expansion)
			{
				return true;
			}
		}
		return false;
	}
}
