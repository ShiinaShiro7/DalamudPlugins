using System;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class RepairSettings
{
	private const int ThresholdMinPercent = 5;

	private const int ThresholdMaxPercent = 80;

	private const string ThresholdFormat = "%d%%";

	private static readonly RepairMode[] modes = new RepairMode[3]
	{
		RepairMode.SelfThenNpc,
		RepairMode.SelfOnly,
		RepairMode.NpcOnly
	};

	private static readonly LocString[] ModeNames = new LocString[3]
	{
		L.Safety.RepairSelfThenNpcName,
		L.Safety.RepairSelfOnlyName,
		L.Safety.RepairNpcOnlyName
	};

	private static readonly LocString[] ModeDetails = new LocString[3]
	{
		L.Safety.RepairSelfThenNpcDetail,
		L.Safety.RepairSelfOnlyDetail,
		L.Safety.RepairNpcOnlyDetail
	};

	private static readonly string[] modeLabels = new string[ModeNames.Length];

	private static RepairNpc? labelledNpc;

	private static LanguageInfo? labelLanguage;

	private static string npcLabel = string.Empty;

	private static SliderFormat thresholdFormat;

	public static void Draw(Configuration configuration)
	{
		DrawTriggerGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_repair_source", configuration.AutoRepair);
		if (styleDisposable != null)
		{
			DrawSourceGroup(configuration);
		}
	}

	private static void DrawTriggerGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.RepairTrigger)))
		{
			bool value = configuration.AutoRepair;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.AutoRepair), Loc.T(L.Safety.AutoRepairHelp), "##atm_repair_on", ref value))
			{
				configuration.AutoRepair = value;
				configuration.SaveDebounced();
			}
			using (Motion.PushSwitch("##atm_repair_body", configuration.AutoRepair))
			{
				DrawTriggerBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawTriggerBody(Configuration configuration)
	{
		if (!configuration.AutoRepair)
		{
			SettingsControls.Note(Loc.T(L.Safety.AutoRepairOff));
			return;
		}
		int value = configuration.AutoRepairThresholdPercent;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.RepairThreshold), Loc.T(L.Safety.RepairThresholdHelp), "##atm_repair_threshold", ref value, 5, 80, thresholdFormat.For("%d%%")))
		{
			configuration.AutoRepairThresholdPercent = Math.Clamp(value, 5, 80);
			configuration.SaveDebounced();
		}
	}

	private static void DrawSourceGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.RepairSource)))
		{
			SettingsControls.Translate(ModeNames, modeLabels);
			int selected = Math.Max(0, Array.IndexOf(modes, configuration.RepairMode));
			if (SettingsControls.ComboRow(Loc.T(L.Safety.RepairSource), Loc.T(ModeDetails[selected]), Loc.T(L.Safety.RepairSourceHelp), "##atm_repair_mode", ref selected, modeLabels))
			{
				configuration.RepairMode = modes[selected];
				configuration.SaveDebounced();
			}
			using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_repair_npc_section", configuration.RepairMode != RepairMode.SelfOnly);
			if (styleDisposable != null)
			{
				DrawCustomNpc(configuration);
				SettingsControls.Note(Loc.T(L.Safety.NpcNote));
			}
		}
		Gw.EndSection();
	}

	private static void DrawCustomNpc(Configuration configuration)
	{
		RepairNpc preferredRepairNpc = configuration.PreferredRepairNpc;
		Gw.BeginRow(Loc.T(L.Safety.CustomNpc), (preferredRepairNpc == null) ? Loc.T(L.Safety.NpcNone) : NpcLabel(preferredRepairNpc), "##atm_repair_npc");
		bool flag = Gw.Button(Loc.T(L.Safety.SetFromTarget), ButtonStyle.Tinted, ButtonSize.Small);
		Gw.Tooltip(Loc.T(L.Safety.CustomNpcHelp));
		bool flag2 = false;
		if (preferredRepairNpc != null)
		{
			ImGui.SameLine();
			flag2 = Gw.Button(Loc.T(L.Common.Clear), ButtonStyle.Plain, ButtonSize.Small);
		}
		Gw.EndRow();
		if (flag)
		{
			CaptureTarget(configuration);
		}
		if (flag2)
		{
			configuration.PreferredRepairNpc = null;
			configuration.SaveDebounced();
		}
	}

	private static void CaptureTarget(Configuration configuration)
	{
		RepairNpc repairNpc = RepairOps.CaptureTargetAsRepairNpc();
		if (repairNpc == null)
		{
			Svc.Chat.PrintError("[ATM] " + Loc.T(L.Safety.NoTargetChat));
			return;
		}
		configuration.PreferredRepairNpc = repairNpc;
		configuration.SaveDebounced();
		Svc.Chat.Print("[ATM] " + Loc.T(L.Safety.NpcSetChat, repairNpc.Name, TerritoryNames.Of(repairNpc.TerritoryId)));
	}

	private static string NpcLabel(RepairNpc npc)
	{
		if (npc == labelledNpc && Loc.Current == labelLanguage)
		{
			return npcLabel;
		}
		labelledNpc = npc;
		labelLanguage = Loc.Current;
		npcLabel = Loc.T(L.Safety.NpcSet, GameGlyphs.Cover(npc.Name), TerritoryNames.Of(npc.TerritoryId));
		return npcLabel;
	}
}
