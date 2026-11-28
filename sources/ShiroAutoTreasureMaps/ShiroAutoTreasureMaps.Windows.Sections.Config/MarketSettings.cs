using System;
using ShiroAutoTreasureMaps.Core.External;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Travel;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class MarketSettings
{
	private const int GilMax = 100000000;

	private const int CapMax = 10000000;

	private const string CapRowId = "##atm_market_cap";

	private static LanguageInfo? boardLanguage;

	private static string[] boardNames = Array.Empty<string>();

	private static string[] boardDetails = Array.Empty<string>();

	private static readonly NumberField.Buffer budgetBuffer = new NumberField.Buffer();

	private static readonly NumberField.Buffer keepBuffer = new NumberField.Buffer();

	private static readonly NumberField.Buffer savingsBuffer = new NumberField.Buffer();

	private static NumberField.Buffer[] capBuffers = Array.Empty<NumberField.Buffer>();

	public static void Draw(Configuration configuration, TreasureCatalog catalog)
	{
		DrawBuyingGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_market_caps", configuration.MarketBuyingEnabled);
		if (styleDisposable != null)
		{
			DrawCapsGroup(configuration, catalog);
		}
	}

	private static void DrawBuyingGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Market.Group)))
		{
			bool value = configuration.MarketBuyingEnabled;
			if (SettingsControls.ToggleRow(Loc.T(L.Market.Enabled), Loc.T(L.Market.EnabledHelp), "##atm_market_on", ref value))
			{
				configuration.MarketBuyingEnabled = value;
				configuration.SaveDebounced();
			}
			using (Motion.PushSwitch("##atm_market_body", configuration.MarketBuyingEnabled))
			{
				DrawBuyingBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawBuyingBody(Configuration configuration)
	{
		if (!configuration.MarketBuyingEnabled)
		{
			SettingsControls.Note(Loc.T(L.Market.Off));
			return;
		}
		string unitFormat = Loc.T(L.Market.GilFormat);
		int value = configuration.MarketRunBudget;
		if (SettingsControls.NumberRow(Loc.T(L.Market.Budget), Loc.T(L.Market.BudgetHelp), "##atm_market_budget", budgetBuffer, ref value, 100000000, unitFormat))
		{
			configuration.MarketRunBudget = value;
			configuration.SaveDebounced();
		}
		int value2 = configuration.MarketKeepGil;
		if (SettingsControls.NumberRow(Loc.T(L.Market.KeepGil), Loc.T(L.Market.KeepGilHelp), "##atm_market_keep", keepBuffer, ref value2, 100000000, unitFormat))
		{
			configuration.MarketKeepGil = value2;
			configuration.SaveDebounced();
		}
		DrawBoardRow(configuration);
		bool value3 = configuration.MarketBuyAhead;
		if (SettingsControls.ToggleRow(Loc.T(L.Market.BuyAhead), Loc.T(L.Market.BuyAheadHelp), "##atm_market_ahead", ref value3))
		{
			configuration.MarketBuyAhead = value3;
			configuration.SaveDebounced();
		}
		bool value4 = configuration.MarketSpareFirst;
		if (SettingsControls.ToggleRow(Loc.T(L.Market.SpareFirst), Loc.T(L.Market.SpareFirstHelp), "##atm_market_spare", ref value4))
		{
			configuration.MarketSpareFirst = value4;
			configuration.SaveDebounced();
		}
		bool value7 = configuration.MarketSaddlebagStore;
		if (SettingsControls.ToggleRow(Loc.T(L.Market.SaddlebagStore), Loc.T(L.Market.SaddlebagStoreHelp), "##atm_market_saddlebag", ref value7))
		{
			configuration.MarketSaddlebagStore = value7;
			configuration.SaveDebounced();
		}
		bool value5 = configuration.MarketCrossWorld;
		if (SettingsControls.ToggleRow(Loc.T(L.Market.CrossWorld), Loc.T(L.Market.CrossWorldHelp), "##atm_market_world", ref value5))
		{
			configuration.MarketCrossWorld = value5;
			configuration.SaveDebounced();
		}
		if (configuration.MarketCrossWorld)
		{
			if (!ExternalPlugins.IsInstalled(ExternalPlugin.Lifestream))
			{
				SettingsControls.Note(Loc.T(L.Market.CrossWorldNoLifestream));
			}
			int value6 = configuration.MarketCrossWorldMinSavings;
			if (SettingsControls.NumberRow(Loc.T(L.Market.CrossWorldSavings), Loc.T(L.Market.CrossWorldSavingsHelp), "##atm_market_world_savings", savingsBuffer, ref value6, 100000000, unitFormat))
			{
				configuration.MarketCrossWorldMinSavings = value6;
				configuration.SaveDebounced();
			}
		}
	}

	private static void DrawBoardRow(Configuration configuration)
	{
		ResolveBoardLabels();
		int selected = BoardIndex(configuration.MarketBoard);
		if (SettingsControls.ComboRow(Loc.T(L.Market.Board), boardDetails[selected], Loc.T(L.Market.BoardHelp), "##atm_market_board", ref selected, boardNames))
		{
			configuration.MarketBoard = ((selected != 0) ? MarketBoards.Cities[selected - 1].Choice : MarketBoardChoice.Automatic);
			configuration.SaveDebounced();
		}
	}

	private static void DrawCapsGroup(Configuration configuration, TreasureCatalog catalog)
	{
		if (Gw.BeginSection(Loc.T(L.Market.Caps), Loc.T(L.Market.CapsNote)))
		{
			string help = Loc.T(L.Market.CapHelp);
			ReadOnlySpan<TreasureTier> tiers = catalog.Tiers;
			if (capBuffers.Length < tiers.Length)
			{
				capBuffers = NewBuffers(tiers.Length);
			}
			for (int i = 0; i < tiers.Length; i++)
			{
				TreasureTier tier = tiers[i];
				if (MarketRules.CanBeBought(in tier))
				{
					DrawCapRow(configuration, in tier, help, capBuffers[i]);
				}
			}
		}
		Gw.EndSection();
	}

	private static void DrawCapRow(Configuration configuration, in TreasureTier tier, string help, NumberField.Buffer buffer)
	{
		int current = MarketRules.CapOf(configuration, tier.Rank);
		ImGui.PushID((nint)tier.Rank);
		TierRow.Begin(tier.Name, "##atm_market_cap", tier.TimewornItemId, PatchBadge.Label(tier.Patch));
		bool flag = NumberField.Draw(buffer, current, 10000000, Loc.T(L.Market.GilFormat), Loc.T(L.Market.NotSet), out var value, help);
		Gw.EndRow();
		ImGui.PopID();
		if (flag)
		{
			MarketRules.SetCap(configuration, tier.Rank, value);
		}
	}

	private static NumberField.Buffer[] NewBuffers(int count)
	{
		NumberField.Buffer[] array = new NumberField.Buffer[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = new NumberField.Buffer();
		}
		return array;
	}

	private static int BoardIndex(MarketBoardChoice choice)
	{
		ReadOnlySpan<CityBoard> cities = MarketBoards.Cities;
		for (int i = 0; i < cities.Length; i++)
		{
			if (cities[i].Choice == choice)
			{
				return i + 1;
			}
		}
		return 0;
	}

	private static void ResolveBoardLabels()
	{
		if (boardLanguage != Loc.Current || boardNames.Length == 0)
		{
			ReadOnlySpan<CityBoard> cities = MarketBoards.Cities;
			boardNames = new string[cities.Length + 1];
			boardDetails = new string[cities.Length + 1];
			boardNames[0] = Loc.T(L.Market.BoardAutoName);
			boardDetails[0] = Loc.T(L.Market.BoardAutoDetail);
			for (int i = 0; i < cities.Length; i++)
			{
				boardNames[i + 1] = TerritoryNames.Of(cities[i].TerritoryId);
				boardDetails[i + 1] = Loc.T(RouteDetail(cities[i].Route));
			}
			boardLanguage = Loc.Current;
		}
	}

	private static LocString RouteDetail(MarketBoardRoute route)
	{
		return route switch
		{
			MarketBoardRoute.Aetheryte => L.Market.BoardAetheryteDetail, 
			MarketBoardRoute.Aethernet => L.Market.BoardAethernetDetail, 
			_ => L.Market.BoardDistrictDetail, 
		};
	}
}
