using System;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class PostRunSettings
{
	private const int MaxLength = 1000;

	private const int MinLines = 3;

	private const int MaxLines = 8;

	public static void Draw(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Settings.PostRunGroup), Loc.T(L.Settings.PostRunCaption)))
		{
			SettingsControls.HeaderRow(Loc.T(L.Settings.PostRunLabel), "##atm_general_postrun_row");
			DrawEditor(configuration);
		}
		Gw.EndSection();
	}

	private static void DrawEditor(Configuration configuration)
	{
		string text = configuration.PostRunCommands;
		int num = 1;
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n')
			{
				num++;
			}
		}
		bool flag = Gw.TextArea(ref text, default, Math.Clamp(num + 1, 3, 8), 1000);
		Gw.TooltipFor(ImGui.IsItemHovered() && !ImGui.IsItemActive(), Loc.T(L.Settings.PostRunHelp));
		if (flag)
		{
			configuration.PostRunCommands = text;
			configuration.SaveDebounced();
		}
	}
}
