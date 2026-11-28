using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Game.Watchers;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class GmAlertSettings
{
	private const int BeepCountMin = 1;

	private const int BeepCountMax = 20;

	private const int BeepLengthMinMs = 50;

	private const int BeepLengthMaxMs = 1000;

	private const int BeepPitchMinHz = 100;

	private const int BeepPitchMaxHz = 5000;

	private const int CommandMaxLength = 200;

	private const string CommandHint = "/logout";

	private const string OrdinalSeparator = ".  ";

	private static readonly string removeGlyph = FontAwesomeIcon.Times.ToIconString();

	private static string commandDraft = string.Empty;

	private static string[] commandTitles = Array.Empty<string>();

	private static string[] commandSources = Array.Empty<string>();

	private static SliderFormat beepCountFormat;

	private static SliderFormat beepLengthFormat;

	private static SliderFormat beepPitchFormat;

	public static void Draw(Configuration configuration)
	{
		DrawAlertsGroup(configuration);
		DrawActionsGroup(configuration);
	}

	private static void DrawAlertsGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.GmAlerts)))
		{
			bool value = configuration.GmAlertStopRun;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.GmStopRun), Loc.T(L.Safety.GmStopRunHelp), "##atm_gm_stop", ref value))
			{
				configuration.GmAlertStopRun = value;
				configuration.SaveDebounced();
			}
			bool value2 = configuration.GmAlertToast;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.GmToast), Loc.T(L.Safety.GmToastHelp), "##atm_gm_toast", ref value2))
			{
				configuration.GmAlertToast = value2;
				configuration.SaveDebounced();
			}
			bool value3 = configuration.GmAlertChat;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.GmChat), Loc.T(L.Safety.GmChatHelp), "##atm_gm_chat", ref value3))
			{
				configuration.GmAlertChat = value3;
				configuration.SaveDebounced();
			}
			bool value4 = configuration.GmAlertSound;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.GmSound), Loc.T(L.Safety.GmSoundHelp), "##atm_gm_sound", ref value4))
			{
				configuration.GmAlertSound = value4;
				configuration.SaveDebounced();
			}
			using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_gm_beep", configuration.GmAlertSound);
			if (styleDisposable != null)
			{
				DrawBeepRows(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawBeepRows(Configuration configuration)
	{
		int value = configuration.GmAlertBeepCount;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.BeepCount), Loc.T(L.Safety.BeepCountHelp), "##atm_gm_beep_count", ref value, 1, 20, beepCountFormat.For(Loc.T(L.Safety.BeepCountFormat))))
		{
			configuration.GmAlertBeepCount = Math.Clamp(value, 1, 20);
			configuration.SaveDebounced();
		}
		int value2 = configuration.GmAlertBeepDurationMs;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.BeepLength), Loc.T(L.Safety.BeepLengthHelp), "##atm_gm_beep_length", ref value2, 50, 1000, beepLengthFormat.For(Loc.T(L.Safety.BeepLengthFormat))))
		{
			configuration.GmAlertBeepDurationMs = Math.Clamp(value2, 50, 1000);
			configuration.SaveDebounced();
		}
		int value3 = configuration.GmAlertBeepFrequencyHz;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.BeepPitch), Loc.T(L.Safety.BeepPitchHelp), "##atm_gm_beep_pitch", ref value3, 100, 5000, beepPitchFormat.For(Loc.T(L.Safety.BeepPitchFormat))))
		{
			configuration.GmAlertBeepFrequencyHz = Math.Clamp(value3, 100, 5000);
			configuration.SaveDebounced();
		}
		Gw.BeginRow(Loc.T(L.Safety.Test), default, "##atm_gm_beep_test");
		if (Gw.Button(Loc.T(L.Safety.Preview), ButtonStyle.Tinted, ButtonSize.Small, default, 0f, Styling.ToGlasswork(Styling.AccentAmber)))
		{
			GmAlertWatcher.PlayBeeps(configuration.GmAlertBeepCount, configuration.GmAlertBeepFrequencyHz, configuration.GmAlertBeepDurationMs);
		}
		Gw.EndRow();
	}

	private static void DrawActionsGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.GmActions)))
		{
			DrawCommandInput(configuration);
			DrawCommandList(configuration);
			bool value = configuration.GmAlertKillGame;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.GmKill), Loc.T(L.Safety.GmKillHelp), "##atm_gm_kill", ref value))
			{
				configuration.GmAlertKillGame = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawCommandInput(Configuration configuration)
	{
		string text = commandDraft;
		Gw.BeginRow(Loc.T(L.Safety.GmCommands), default, "##atm_gm_commands_row");
		ImGui.SetNextItemWidth(360f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_gm_command_input");
		bool flag = Gw.TextField(ref text, "/logout", default, 200, password: false, default, ImGuiInputTextFlags.EnterReturnsTrue);
		ImGui.PopID();
		Gw.TooltipFor(ImGui.IsItemHovered() && !ImGui.IsItemActive(), Loc.T(L.Safety.GmCommandsHelp));
		commandDraft = text;
		ImGui.SameLine();
		bool flag2 = Gw.Button(Loc.T(L.Safety.Add), ButtonStyle.Tinted, ButtonSize.Small, default, 0f, Styling.ToGlasswork(Styling.AccentMint));
		Gw.EndRow();
		if (flag || flag2)
		{
			AddCommand(configuration, commandDraft);
			commandDraft = string.Empty;
		}
	}

	private static void DrawCommandList(Configuration configuration)
	{
		List<string> gmAlertCommands = configuration.GmAlertCommands;
		if (gmAlertCommands.Count == 0)
		{
			SettingsControls.Note(Loc.T(L.Safety.NoCommands));
			return;
		}
		int num = -1;
		for (int i = 0; i < gmAlertCommands.Count; i++)
		{
			ImGui.PushID(i);
			Gw.BeginRow(CommandTitle(i, gmAlertCommands[i]), default, "##atm_gm_command");
			if (Gw.IconButton(removeGlyph, ButtonStyle.Plain, ButtonSize.Small, Loc.T(L.Safety.Remove), Styling.ToGlasswork(Styling.AccentRose)))
			{
				num = i;
			}
			Gw.EndRow();
			ImGui.PopID();
		}
		if (num >= 0)
		{
			gmAlertCommands.RemoveAt(num);
			configuration.SaveDebounced();
		}
	}

	private static string CommandTitle(int index, string command)
	{
		if (index >= commandTitles.Length)
		{
			Array.Resize(ref commandTitles, Math.Max(index + 1, commandTitles.Length * 2));
			Array.Resize(ref commandSources, commandTitles.Length);
		}
		if ((object)commandSources[index] != command)
		{
			commandSources[index] = command;
			commandTitles[index] = NumberText.Of(index + 1) + ".  " + command;
		}
		return commandTitles[index];
	}

	private static void AddCommand(Configuration configuration, string raw)
	{
		string text = raw.Trim();
		if (text.Length != 0)
		{
			string item = (text.StartsWith('/') ? text : ("/" + text));
			if (!configuration.GmAlertCommands.Contains(item))
			{
				configuration.GmAlertCommands.Add(item);
				configuration.SaveDebounced();
			}
		}
	}
}
