using System;
using ShiroAutoTreasureMaps.Core.Localization;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class DailyMapSettings
{
	private const int VisitsMin = 1;

	private const int VisitsMax = 20;

	private static readonly DailyMapGatherer[] gatherers = new DailyMapGatherer[3]
	{
		DailyMapGatherer.Automatic,
		DailyMapGatherer.Miner,
		DailyMapGatherer.Botanist
	};

	private static readonly LocString[] GathererNames = new LocString[3]
	{
		L.Gather.GathererAutomaticName,
		L.Gather.GathererMinerName,
		L.Gather.GathererBotanistName
	};

	private static readonly LocString[] GathererDetails = new LocString[3]
	{
		L.Gather.GathererAutomaticDetail,
		L.Gather.GathererMinerDetail,
		L.Gather.GathererBotanistDetail
	};

	private static readonly string[] gathererLabels = new string[GathererNames.Length];

	private static SliderFormat visitsFormat;

	public static void Draw(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Gather.Group), Loc.T(L.Gather.TierNote)))
		{
			bool value = configuration.GatherDailyMap;
			if (SettingsControls.ToggleRow(Loc.T(L.Gather.Enabled), Loc.T(L.Gather.EnabledHelp), "##atm_gather_enabled", ref value))
			{
				configuration.GatherDailyMap = value;
				configuration.SaveDebounced();
			}
			SettingsControls.Translate(GathererNames, gathererLabels);
			int selected = Math.Max(0, Array.IndexOf(gatherers, configuration.DailyMapGatherer));
			if (SettingsControls.ComboRow(Loc.T(L.Gather.Gatherer), Loc.T(GathererDetails[selected]), Loc.T(L.Gather.GathererHelp), "##atm_gather_gatherer", ref selected, gathererLabels))
			{
				configuration.DailyMapGatherer = gatherers[selected];
				configuration.SaveDebounced();
			}
			int value2 = configuration.DailyMapNodeVisits;
			if (SettingsControls.SliderRow(Loc.T(L.Gather.Visits), Loc.T(L.Gather.VisitsHelp), "##atm_gather_visits", ref value2, 1, 20, visitsFormat.For(Loc.T(L.Gather.VisitsFormat))))
			{
				configuration.DailyMapNodeVisits = Math.Clamp(value2, 1, 20);
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}
}
