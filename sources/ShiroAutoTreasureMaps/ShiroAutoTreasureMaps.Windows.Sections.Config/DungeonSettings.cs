using System;
using ShiroAutoTreasureMaps.Core.Dungeon;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Travel;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class DungeonSettings
{
	private const string GateOverrideId = "##atm_dungeon_gate_each";

	private const string BonusOverrideId = "##atm_dungeon_bonus_each_row";

	private const string BonusOverridesNodeId = "###atm_dungeon_bonus_each";

	private static readonly LocString[] GateNames = new LocString[3]
	{
		L.Dungeon.GateRandomName,
		L.Dungeon.GateLeftName,
		L.Dungeon.GateRightName
	};

	private static readonly LocString[] GateDetails = new LocString[3]
	{
		L.Dungeon.GateRandomDetail,
		L.Dungeon.GateLeftDetail,
		L.Dungeon.GateRightDetail
	};

	private static readonly string[] gateLabels = new string[GateNames.Length];

	private static readonly LocString[] GateOverrideNames = new LocString[4]
	{
		L.Dungeon.GateRandomName,
		L.Dungeon.GateLeftName,
		L.Dungeon.GateRightName,
		L.Dungeon.GateDefaultName
	};

	private static readonly string[] gateOverrideLabels = new string[GateOverrideNames.Length];

	private static readonly LocString[] BonusOverrideNames = new LocString[2]
	{
		L.Dungeon.BonusFirstName,
		L.Dungeon.BonusLastName
	};

	private static readonly string[] bonusOverrideLabels = new string[BonusOverrideNames.Length];

	private static readonly LocString[] LureNames = new LocString[3]
	{
		L.Dungeon.LureAskName,
		L.Dungeon.LureOpenName,
		L.Dungeon.LureAutoName
	};

	private static readonly LocString[] LureDetails = new LocString[3]
	{
		L.Dungeon.LureAskDetail,
		L.Dungeon.LureOpenDetail,
		L.Dungeon.LureAutoDetail
	};

	private static readonly string[] lureLabels = new string[LureNames.Length];

	private static CachedText bonusOverridesTitle;

	private static CachedText bonusOverridesSummary;

	public static void Draw(Configuration configuration)
	{
		DrawPortal(configuration);
		DrawGates(configuration);
		DrawBonusEnemies(configuration);
		DrawLure(configuration);
		DrawSpoiler(configuration);
		DrawFever(configuration);
	}

	private static void DrawPortal(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupPortal)))
		{
			bool value = configuration.DungeonEnterPortal;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.EnterPortal), Loc.T(L.Dungeon.EnterPortalHelp), "##atm_dungeon_portal", ref value))
			{
				configuration.DungeonEnterPortal = value;
				configuration.SaveDebounced();
			}
			bool value2 = configuration.PartyEnterPortal;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.PartyEnterPortal), Loc.T(L.Dungeon.PartyEnterPortalHelp), "##atm_dungeon_portal_party", ref value2))
			{
				configuration.PartyEnterPortal = value2;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawGates(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupGates)))
		{
			SettingsControls.Translate(GateNames, gateLabels);
			int selected = Math.Clamp((int)configuration.DungeonGatePolicy, 0, GateNames.Length - 1);
			if (SettingsControls.ComboRow(Loc.T(L.Dungeon.GatePolicy), Loc.T(GateDetails[selected]), Loc.T(L.Dungeon.GatePolicyHelp), "##atm_dungeon_gate", ref selected, gateLabels))
			{
				configuration.DungeonGatePolicy = (GatePolicy)selected;
				configuration.SaveDebounced();
			}
			bool value = configuration.DungeonFollowGateHint;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.FollowHint), Loc.T(L.Dungeon.FollowHintHelp), "##atm_dungeon_hint", ref value))
			{
				configuration.DungeonFollowGateHint = value;
				configuration.SaveDebounced();
			}
			SettingsControls.Translate(GateOverrideNames, gateOverrideLabels);
			ReadOnlySpan<TreasureDungeonHandler> all = DungeonRegistry.All;
			for (int i = 0; i < all.Length; i++)
			{
				DungeonProfile profile = all[i].Profile;
				if (profile.Kind == DungeonKind.Gate)
				{
					DrawGateOverride(configuration, profile);
				}
			}
		}
		Gw.EndSection();
	}

	private static void DrawGateOverride(Configuration configuration, DungeonProfile profile)
	{
		string key = profile.Key;
		int selected = Math.Clamp((int)(configuration.DungeonGatePolicyOverrides.TryGetValue(key, out var value) ? value : GatePolicy.Default), 0, GateOverrideNames.Length - 1);
		ImGui.PushID(key);
		bool flag = SettingsControls.ComboRow(TerritoryNames.Of(profile.TerritoryId), string.Empty, Loc.T(L.Dungeon.PerDungeonHelp), "##atm_dungeon_gate_each", ref selected, gateOverrideLabels);
		ImGui.PopID();
		if (flag)
		{
			GatePolicy gatePolicy = (GatePolicy)selected;
			if (gatePolicy == GatePolicy.Default)
			{
				configuration.DungeonGatePolicyOverrides.Remove(key);
			}
			else
			{
				configuration.DungeonGatePolicyOverrides[key] = gatePolicy;
			}
			configuration.SaveDebounced();
		}
	}

	private static void DrawBonusEnemies(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupBonus)))
		{
			bool value = configuration.DungeonPreferBonusEnemies;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.PreferBonus), Loc.T(L.Dungeon.PreferBonusHelp), "##atm_dungeon_bonus", ref value))
			{
				configuration.DungeonPreferBonusEnemies = value;
				configuration.SaveDebounced();
			}
			if (configuration.DungeonPreferBonusEnemies)
			{
				DrawBonusOverrides(configuration);
			}
			bool value2 = configuration.DungeonMandragorasInOrder;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.MandragorasInOrder), Loc.T(L.Dungeon.MandragorasInOrderHelp), "##atm_dungeon_mandragoras", ref value2))
			{
				configuration.DungeonMandragorasInOrder = value2;
				configuration.SaveDebounced();
			}
			SettingsControls.Note(Loc.T(L.Dungeon.MandragorasSoloNote), Styling.AccentAmber);
		}
		Gw.EndSection();
	}

	private static void DrawBonusOverrides(Configuration configuration)
	{
		int num = 0;
		foreach (bool value in configuration.DungeonPreferBonusOverrides.Values)
		{
			if (!value)
			{
				num++;
			}
		}
		string text = bonusOverridesTitle.Get(0L, (long _) => Loc.T(L.Dungeon.PerDungeonBonus) + "###atm_dungeon_bonus_each");
		if (!Gw.TreeNode(trailing: bonusOverridesSummary.Get(num, (long count) => (count != 0L) ? Loc.Plural(L.Dungeon.PerDungeonCustom, (int)count) : Loc.T(L.Dungeon.PerDungeonNone)), label: text))
		{
			return;
		}
		SettingsControls.Translate(BonusOverrideNames, bonusOverrideLabels);
		ReadOnlySpan<TreasureDungeonHandler> all = DungeonRegistry.All;
		for (int num2 = 0; num2 < all.Length; num2++)
		{
			DungeonProfile profile = all[num2].Profile;
			if (profile.BonusNameIds.Length != 0)
			{
				DrawBonusOverride(configuration, profile);
			}
		}
		Gw.TreePop();
	}

	private static void DrawBonusOverride(Configuration configuration, DungeonProfile profile)
	{
		string key = profile.Key;
		int selected = ((configuration.DungeonPreferBonusOverrides.TryGetValue(key, out var value) && !value) ? 1 : 0);
		ImGui.PushID(key);
		bool flag = SettingsControls.ComboRow(TerritoryNames.Of(profile.TerritoryId), string.Empty, Loc.T(L.Dungeon.PerDungeonBonusHelp), "##atm_dungeon_bonus_each_row", ref selected, bonusOverrideLabels);
		ImGui.PopID();
		if (flag)
		{
			if (selected == 0)
			{
				configuration.DungeonPreferBonusOverrides.Remove(key);
			}
			else
			{
				configuration.DungeonPreferBonusOverrides[key] = false;
			}
			configuration.SaveDebounced();
		}
	}

	private static void DrawLure(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupLure)))
		{
			SettingsControls.Translate(LureNames, lureLabels);
			int selected = Math.Clamp((int)configuration.DungeonLurePolicy, 0, LureNames.Length - 1);
			if (SettingsControls.ComboRow(Loc.T(L.Dungeon.LurePolicy), Loc.T(LureDetails[selected]), Loc.T(L.Dungeon.LurePolicyHelp), "##atm_dungeon_lure", ref selected, lureLabels))
			{
				configuration.DungeonLurePolicy = (LurePolicy)selected;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawSpoiler(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupSpoiler)))
		{
			bool value = configuration.VaultSpoiler;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.VaultSpoiler), Loc.T(L.Dungeon.VaultSpoilerHelp), "##atm_dungeon_vault_spoiler", ref value))
			{
				configuration.VaultSpoiler = value;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}

	private static void DrawFever(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Dungeon.GroupFever)))
		{
			bool value = configuration.VaultFeverSacks;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.FeverSacks), Loc.T(L.Dungeon.FeverSacksHelp), "##atm_dungeon_fever_sacks", ref value))
			{
				configuration.VaultFeverSacks = value;
				configuration.SaveDebounced();
			}
			bool value2 = configuration.VaultPauseOnFever;
			if (SettingsControls.ToggleRow(Loc.T(L.Dungeon.FeverPause), Loc.T(L.Dungeon.FeverPauseHelp), "##atm_dungeon_fever_pause", ref value2))
			{
				configuration.VaultPauseOnFever = value2;
				configuration.SaveDebounced();
			}
		}
		Gw.EndSection();
	}
}
