using System;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class HumanizerSettings
{
	private readonly record struct DelayRow(HumanAction Action, LocString Label, LocString Help, string Id);

	private const int MapsMin = 1;

	private const int MapsMax = 200;

	private const int BreakMinutesMin = 1;

	private const int BreakMinutesMax = 60;

	private const int PauseSecondsMax = 60;

	private const int WanderMetersMin = 5;

	private const int WanderMetersMax = 200;

	private const string CityRowId = "##atm_humanizer_city";

	private static readonly DelayRow[] delayRows = new DelayRow[5]
	{
		new DelayRow(HumanAction.MoveOff, L.Humanizer.MoveOff, L.Humanizer.MoveOffHelp, "##atm_human_moveoff"),
		new DelayRow(HumanAction.Teleport, L.Humanizer.Teleport, L.Humanizer.TeleportHelp, "##atm_human_teleport"),
		new DelayRow(HumanAction.Dig, L.Humanizer.Dig, L.Humanizer.DigHelp, "##atm_human_dig"),
		new DelayRow(HumanAction.OpenCoffer, L.Humanizer.OpenCoffer, L.Humanizer.OpenCofferHelp, "##atm_human_coffer"),
		new DelayRow(HumanAction.Engage, L.Humanizer.Engage, L.Humanizer.EngageHelp, "##atm_human_engage")
	};

	private static SliderFormat delayFormat;

	private static SliderFormat mapsFormat;

	private static SliderFormat breakFormat;

	private static SliderFormat pauseFormat;

	private static SliderFormat wanderFormat;

	public static void Draw(Configuration configuration)
	{
		DrawDelaysGroup(configuration);
		DrawBreaksGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_humanizer_more", configuration.CityBreaksEnabled);
		if (styleDisposable != null)
		{
			DrawWanderingGroup(configuration);
			DrawCitiesGroup(configuration);
		}
	}

	private static void DrawDelaysGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Humanizer.Group)))
		{
			bool value = configuration.ReactionDelaysEnabled;
			if (SettingsControls.ToggleRow(Loc.T(L.Humanizer.Enabled), Loc.T(L.Humanizer.EnabledHelp), "##atm_human_enabled", ref value))
			{
				configuration.ReactionDelaysEnabled = value;
				configuration.SaveDebounced();
			}
			using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_human_delays", configuration.ReactionDelaysEnabled);
			if (styleDisposable != null)
			{
				string format = delayFormat.For(Loc.T(L.Humanizer.SecondsFormat));
				for (int i = 0; i < delayRows.Length; i++)
				{
					DrawDelayRange(configuration, in delayRows[i], format);
				}
			}
		}
		Gw.EndSection();
	}

	private static void DrawDelayRange(Configuration configuration, in DelayRow row, string format)
	{
		DelayRange delayRange = configuration.DelayFor(row.Action);
		float shortest = delayRange.MinSeconds;
		float longest = delayRange.MaxSeconds;
		if (SettingsControls.RangeRow(Loc.T(row.Label), Loc.T(row.Help), row.Id, ref shortest, ref longest, 0f, 15f, 0.1f, format))
		{
			configuration.SetDelay(row.Action, new DelayRange(shortest, longest));
			configuration.SaveDebounced();
		}
	}

	private static void DrawBreaksGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.HumanizerBreaks)))
		{
			bool value = configuration.CityBreaksEnabled;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.HumanizerEnable), Loc.T(L.Safety.HumanizerEnableHelp), "##atm_humanizer_on", ref value))
			{
				configuration.CityBreaksEnabled = value;
				configuration.SaveDebounced();
			}
			using (Motion.PushSwitch("##atm_humanizer_body", configuration.CityBreaksEnabled))
			{
				DrawBreaksBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawBreaksBody(Configuration configuration)
	{
		if (!configuration.CityBreaksEnabled)
		{
			SettingsControls.Note(Loc.T(L.Safety.HumanizerOff));
			return;
		}
		int value = configuration.HumanizerMapsBeforeBreak;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.MapsBetween), Loc.T(L.Safety.MapsBetweenHelp), "##atm_humanizer_maps", ref value, 1, 200, mapsFormat.For(Loc.T(L.Safety.MapsFormat))))
		{
			configuration.HumanizerMapsBeforeBreak = Math.Clamp(value, 1, 200);
			configuration.SaveDebounced();
		}
		int shortest = configuration.HumanizerBreakMinMinutes;
		int longest = configuration.HumanizerBreakMaxMinutes;
		if (SettingsControls.RangeRow(Loc.T(L.Safety.BreakLength), Loc.T(L.Safety.BreakLengthHelp), "##atm_humanizer_break", ref shortest, ref longest, 1, 60, breakFormat.For(Loc.T(L.Safety.MinutesFormat))))
		{
			configuration.HumanizerBreakMinMinutes = shortest;
			configuration.HumanizerBreakMaxMinutes = longest;
			configuration.SaveDebounced();
		}
	}

	private static void DrawWanderingGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.HumanizerWandering)))
		{
			int shortest = configuration.HumanizerPauseMinSeconds;
			int longest = configuration.HumanizerPauseMaxSeconds;
			if (SettingsControls.RangeRow(Loc.T(L.Safety.PauseBetween), Loc.T(L.Safety.PauseBetweenHelp), "##atm_humanizer_pause", ref shortest, ref longest, 0, 60, pauseFormat.For(Loc.T(L.Safety.SecondsFormat))))
			{
				configuration.HumanizerPauseMinSeconds = shortest;
				configuration.HumanizerPauseMaxSeconds = longest;
				configuration.SaveDebounced();
			}
			int shortest2 = configuration.HumanizerWanderMinMeters;
			int longest2 = configuration.HumanizerWanderMaxMeters;
			if (SettingsControls.RangeRow(Loc.T(L.Safety.WalkDistance), Loc.T(L.Safety.WalkDistanceHelp), "##atm_humanizer_wander", ref shortest2, ref longest2, 5, 200, wanderFormat.For(Loc.T(L.Safety.MetersFormat))))
			{
				configuration.HumanizerWanderMinMeters = shortest2;
				configuration.HumanizerWanderMaxMeters = longest2;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawCitiesGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.HumanizerCities)))
		{
			SettingsControls.HeaderRow(Loc.T(L.Safety.AllowedCities), "##atm_humanizer_cities", Loc.T(L.Safety.AllowedCitiesHelp));
			DrawCityList(configuration);
		}
		Gw.EndSection();
	}

	private static void DrawCityList(Configuration configuration)
	{
		ReadOnlySpan<BreakCity> all = BreakCities.All;
		string help = Loc.T(L.Safety.AllowedCitiesHelp);
		bool flag = false;
		for (int i = 0; i < all.Length; i++)
		{
			BreakCity breakCity = all[i];
			if (i == 0 || all[i - 1].Expansion != breakCity.Expansion)
			{
				SettingsControls.Note(ExpansionLabels.Name(breakCity.Expansion), Styling.TextDim);
			}
			flag |= DrawCityToggle(configuration, breakCity.TerritoryId, help);
		}
		if (!flag)
		{
			SettingsControls.Note(Loc.T(L.Safety.NoCities), Styling.AccentRose);
		}
	}

	private static bool DrawCityToggle(Configuration configuration, uint territoryId, string help)
	{
		bool value = configuration.HumanizerCities.Contains(territoryId);
		ImGui.PushID((int)territoryId);
		bool flag = SettingsControls.ToggleRow(TerritoryNames.Of(territoryId), help, "##atm_humanizer_city", ref value);
		ImGui.PopID();
		if (!flag)
		{
			return value;
		}
		if (value)
		{
			configuration.HumanizerCities.Add(territoryId);
		}
		else
		{
			configuration.HumanizerCities.Remove(territoryId);
		}
		configuration.SaveDebounced();
		return value;
	}
}
