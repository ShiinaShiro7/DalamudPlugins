using System;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class GeneralSettings
{
	private const int MapLimitMax = 200;

	private const int MinuteLimitMax = 600;

	private const int FailureLimitMin = 1;

	private const int FailureLimitMax = 10;

	private const float AppearanceWidth = 200f;

	private static readonly AfterRunAction[] afterRunOrder = new AfterRunAction[4]
	{
		AfterRunAction.StayLoggedIn,
		AfterRunAction.ReturnToInn,
		AfterRunAction.Logout,
		AfterRunAction.CloseGame
	};

	private static readonly LocString[] AfterRunNames = new LocString[4]
	{
		L.Treasure.AfterStayName,
		L.Treasure.AfterInnName,
		L.Treasure.AfterLogoutName,
		L.Treasure.AfterCloseName
	};

	private static readonly LocString[] AfterRunDetails = new LocString[4]
	{
		L.Treasure.AfterStayDetail,
		L.Treasure.AfterInnDetail,
		L.Treasure.AfterLogoutDetail,
		L.Treasure.AfterCloseDetail
	};

	private static readonly string[] afterRunLabels = new string[AfterRunNames.Length];

	private static readonly LocString[] AppearanceNames = new LocString[2]
	{
		L.Settings.AppearanceDark,
		L.Settings.AppearanceLight
	};

	private static readonly string[] appearanceLabels = new string[AppearanceNames.Length];

	private static readonly string linkGlyph = FontAwesomeIcon.ExternalLinkAlt.ToIconString();

	private static SliderFormat mapLimitFormat;

	private static SliderFormat minuteLimitFormat;

	private static SliderFormat failureLimitFormat;

	public static void Draw(Configuration configuration)
	{
		DrawLanguageGroup(configuration);
		DrawThemeGroup(configuration);
		DrawWindowGroup(configuration);
		DrawBehaviorGroup(configuration);
		DrawRunGroup(configuration);
		DrawAfterRunGroup(configuration);
		PostRunSettings.Draw(configuration);
	}

	private static void DrawLanguageGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Settings.Language)))
		{
			Gw.BeginRow(Loc.T(L.Settings.Language), default, "##atm_general_language");
			SettingsControls.DrawLanguageCombo(configuration);
			Gw.Tooltip(Loc.T(L.Settings.LanguageHelp));
			Gw.EndRow();
		}
		Gw.EndSection();
	}

	private static void DrawThemeGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Settings.GroupTheme)))
		{
			Gw.BeginRow(Loc.T(L.Settings.Theme), default, "##atm_general_theme");
			DrawThemeCombo(configuration);
			Gw.Tooltip(Loc.T(L.Settings.ThemeHelp));
			Gw.EndRow();
			Gw.BeginRow(Loc.T(L.Settings.Appearance), default, "##atm_general_appearance");
			DrawAppearance(configuration);
			Gw.Tooltip(Loc.T(L.Settings.AppearanceHelp));
			Gw.EndRow();
			bool value = configuration.DynamicGlyphs;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.DynamicGlyphs), Loc.T(L.Settings.DynamicGlyphsHelp), "##atm_general_dynamicglyphs", ref value))
			{
				configuration.DynamicGlyphs = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
		if (Gw.Button(Loc.T(L.Settings.ThemesBy), ButtonStyle.Plain, ButtonSize.Regular, linkGlyph))
		{
			UrlActions.OpenInBrowser("https://github.com/XeldarAlz/FFXIV-Glasswork");
		}
		Gw.Tooltip("https://github.com/XeldarAlz/FFXIV-Glasswork");
	}

	private static void DrawThemeCombo(Configuration configuration)
	{
		int selected = Themes.IndexOf(configuration.Theme);
		ImGui.SetNextItemWidth(200f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_theme");
		bool flag = Gw.ComboBox(ref selected, Themes.Names);
		ImGui.PopID();
		if (flag)
		{
			configuration.Theme = Themes.IdAt(selected);
			configuration.Save();
			Plugin.Instance.ApplyTheme();
		}
	}

	private static void DrawAppearance(Configuration configuration)
	{
		SettingsControls.Translate(AppearanceNames, appearanceLabels);
		int selected = (configuration.LightTheme ? 1 : 0);
		ImGui.SetNextItemWidth(200f * ImGuiHelpers.GlobalScale);
		if (Gw.Segmented(ref selected, appearanceLabels))
		{
			configuration.LightTheme = selected == 1;
			configuration.Save();
			Plugin.Instance.ApplyTheme();
		}
	}

	private static void DrawWindowGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Settings.GeneralWindow)))
		{
			bool value = configuration.AutoShowOnLogin;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.OpenOnLogin), Loc.T(L.Settings.OpenOnLoginHelp), "##atm_general_autoshow", ref value))
			{
				configuration.AutoShowOnLogin = value;
				configuration.SaveDebounced();
			}
			bool value2 = configuration.DragWindowFromAnywhere;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.DragAnywhere), Loc.T(L.Settings.DragAnywhereHelp), "##atm_general_draganywhere", ref value2))
			{
				configuration.DragWindowFromAnywhere = value2;
				configuration.SaveDebounced();
			}
			bool value3 = configuration.MinimizeInsteadOfCollapse;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.MinimizeInsteadOfCollapse), Loc.T(L.Settings.MinimizeInsteadOfCollapseHelp), "##atm_general_minimizecollapse", ref value3))
			{
				configuration.MinimizeInsteadOfCollapse = value3;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawBehaviorGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Settings.GeneralBehavior)))
		{
			bool value = configuration.AutoPauseInContent;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.AutoPause), Loc.T(L.Settings.AutoPauseHelp), "##atm_general_autopause", ref value))
			{
				configuration.AutoPauseInContent = value;
				configuration.SaveDebounced();
			}
			bool value2 = configuration.AutoResumeOnFault;
			if (SettingsControls.ToggleRow(Loc.T(L.Session.AutoResume), Loc.T(L.Session.AutoResumeHelp), "##atm_general_autoresume", ref value2))
			{
				configuration.AutoResumeOnFault = value2;
				configuration.SaveDebounced();
			}
			bool value3 = configuration.LootPriceEstimates;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.LootPrices), Loc.T(L.Settings.LootPricesHelp), "##atm_general_lootprices", ref value3))
			{
				configuration.LootPriceEstimates = value3;
				configuration.SaveDebounced();
			}
			bool value4 = configuration.TankbusterMitigation;
			if (SettingsControls.ToggleRow(Loc.T(L.Settings.Tankbuster), Loc.T(L.Settings.TankbusterHelp), "##atm_general_tankbuster", ref value4))
			{
				configuration.TankbusterMitigation = value4;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawRunGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Run.SettingsGroup), Loc.T(L.Run.AlsoStops)))
		{
			int value = configuration.RunMapLimit;
			if (SettingsControls.SliderRow(Loc.T(L.Run.MapLimit), Loc.T(L.Run.MapLimitHelp), "##atm_run_maps", ref value, 0, 200, mapLimitFormat.For(Loc.T(L.Safety.MapsFormat), Loc.T(L.Run.NoLimit))))
			{
				configuration.RunMapLimit = Math.Clamp(value, 0, 200);
				configuration.SaveDebounced();
			}
			int value2 = configuration.RunMinuteLimit;
			if (SettingsControls.SliderRow(Loc.T(L.Run.MinuteLimit), Loc.T(L.Run.MinuteLimitHelp), "##atm_run_minutes", ref value2, 0, 600, minuteLimitFormat.For(Loc.T(L.Safety.MinutesFormat), Loc.T(L.Run.NoLimit))))
			{
				configuration.RunMinuteLimit = Math.Clamp(value2, 0, 600);
				configuration.SaveDebounced();
			}
			int value3 = configuration.RunFailureLimit;
			if (SettingsControls.SliderRow(Loc.T(L.Run.FailureLimit), Loc.T(L.Run.FailureLimitHelp), "##atm_run_failures", ref value3, 1, 10, failureLimitFormat.For(Loc.T(L.Safety.MapsFormat))))
			{
				configuration.RunFailureLimit = Math.Clamp(value3, 1, 10);
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawAfterRunGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Treasure.WhenDone)))
		{
			SettingsControls.Translate(AfterRunNames, afterRunLabels);
			int selected = Math.Max(0, Array.IndexOf(afterRunOrder, configuration.AfterRun));
			if (SettingsControls.ComboRow(Loc.T(L.Treasure.WhenDone), Loc.T(AfterRunDetails[selected]), Loc.T(L.Treasure.WhenDoneHelp), "##atm_general_afterrun", ref selected, afterRunLabels))
			{
				configuration.AfterRun = afterRunOrder[selected];
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}
}
