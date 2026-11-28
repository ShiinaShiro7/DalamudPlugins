using System;
using System.Collections.Generic;
using ShiroAutoTreasureMaps.Core.Game.Ops;
using ShiroAutoTreasureMaps.Core.Localization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class ConsumableSettings
{
	private const int RefreshMinutesMax = 29;

	private const float PickerWidth = 340f;

	private const string ItemRowId = "##atm_consumables_item";

	private const long PickerRefreshMs = 1000L;

	private static readonly List<ConsumableEntry> pickerItems = new List<ConsumableEntry>();

	private static readonly NumberedTitles itemTitles = new NumberedTitles();

	private static string[] pickerLabels = Array.Empty<string>();

	private static long pickerRefreshAtMs;

	private static int pickerSelection;

	private static LanguageInfo? buffLabelLanguage;

	private static string wellFedMissing = string.Empty;

	private static string medicatedMissing = string.Empty;

	private static SliderFormat refreshFormat;

	public static void Draw(Configuration configuration)
	{
		DrawConsumableGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_consumables_items_section", configuration.AutoConsume);
		if (styleDisposable != null)
		{
			DrawItemsGroup(configuration);
		}
	}

	private static void DrawConsumableGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.ConsumablesGroup)))
		{
			bool value = configuration.AutoConsume;
			if (SettingsControls.ToggleRow(Loc.T(L.Safety.AutoConsume), Loc.T(L.Safety.AutoConsumeHelp), "##atm_consumables_on", ref value))
			{
				configuration.AutoConsume = value;
				configuration.SaveDebounced();
			}
			using (Motion.PushSwitch("##atm_consumables_body", configuration.AutoConsume))
			{
				DrawConsumableBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawConsumableBody(Configuration configuration)
	{
		if (!configuration.AutoConsume)
		{
			SettingsControls.Note(Loc.T(L.Safety.AutoConsumeOff));
			return;
		}
		int value = configuration.AutoConsumeMinMinutes;
		if (SettingsControls.SliderRow(Loc.T(L.Safety.RefreshUnder), Loc.T(L.Safety.RefreshUnderHelp), "##atm_consumables_minutes", ref value, 0, 29, refreshFormat.For(Loc.T(L.Safety.RefreshFormat), Loc.T(L.Safety.RefreshWornOff))))
		{
			configuration.AutoConsumeMinMinutes = Math.Clamp(value, 0, 29);
			configuration.SaveDebounced();
		}
	}

	private static void DrawItemsGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Safety.ConsumablesItems)))
		{
			DrawAddRow(configuration);
			SettingsControls.HeaderRow(Loc.T(L.Safety.ActiveItems), "##atm_consumables_active", Loc.T(L.Safety.ActiveItemsHelp));
			DrawItemList(configuration);
		}
		Gw.EndSection();
	}

	private static void DrawAddRow(Configuration configuration)
	{
		RefreshPicker(configuration);
		if (pickerItems.Count == 0)
		{
			Gw.BeginRow(Loc.T(L.Safety.AddItem), Loc.T(L.Safety.NoneInBag), "##atm_consumables_add_row");
			Gw.EndRow();
			return;
		}
		pickerSelection = Math.Clamp(pickerSelection, 0, pickerItems.Count - 1);
		bool flag = IsQueued(configuration, pickerItems[pickerSelection].ItemId);
		Gw.BeginRow(Loc.T(L.Safety.AddItem), flag ? Loc.T(L.Safety.AlreadyAdded) : null, "##atm_consumables_add_row");
		ImGui.SetNextItemWidth(340f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_consumables_picker");
		Gw.ComboBox(ref pickerSelection, pickerLabels, default, filter: true, Loc.T(L.Settings.SearchHint), Loc.T(L.Cleanup.NoMatch));
		ImGui.PopID();
		Gw.Tooltip(Loc.T(L.Safety.AddItemHelp));
		ImGui.SameLine();
		ImGui.BeginDisabled(flag);
		bool flag2 = Gw.Button(Loc.T(L.Safety.Add), ButtonStyle.Tinted, ButtonSize.Small, default, 0f, Styling.ToGlasswork(Styling.AccentMint));
		ImGui.EndDisabled();
		Gw.EndRow();
		pickerSelection = Math.Clamp(pickerSelection, 0, pickerItems.Count - 1);
		ConsumableEntry consumableEntry = pickerItems[pickerSelection];
		if (flag2 && !IsQueued(configuration, consumableEntry.ItemId))
		{
			configuration.AutoConsumeItems.Add(new ConsumableEntry
			{
				ItemId = consumableEntry.ItemId,
				Name = consumableEntry.Name,
				StatusId = consumableEntry.StatusId,
				CanBeHq = consumableEntry.CanBeHq
			});
			configuration.SaveDebounced();
			pickerRefreshAtMs = 0L;
		}
	}

	private static void DrawItemList(Configuration configuration)
	{
		List<ConsumableEntry> autoConsumeItems = configuration.AutoConsumeItems;
		if (autoConsumeItems.Count == 0)
		{
			SettingsControls.Note(Loc.T(L.Safety.NoItemsAdded));
			return;
		}
		RefreshBuffLabels();
		int num = -1;
		for (int i = 0; i < autoConsumeItems.Count; i++)
		{
			ConsumableEntry consumableEntry = autoConsumeItems[i];
			bool flag = FoodOps.IsAvailable(consumableEntry);
			ImGui.PushID(i);
			Gw.BeginRow(itemTitles.Of(i, GameGlyphs.Cover(consumableEntry.Name)), default, "##atm_consumables_item");
			ListRows.Status(flag ? BuffName(consumableEntry.StatusId) : MissingLabel(consumableEntry.StatusId), flag ? Styling.TextMuted : Styling.AccentRose);
			if (ListRows.RemoveButton(Loc.T(L.Safety.Remove)))
			{
				num = i;
			}
			Gw.EndRow();
			ImGui.PopID();
		}
		if (num >= 0)
		{
			autoConsumeItems.RemoveAt(num);
			configuration.SaveDebounced();
			pickerRefreshAtMs = 0L;
		}
	}

	private static void RefreshPicker(Configuration configuration)
	{
		long tickCount = Environment.TickCount64;
		if (tickCount >= pickerRefreshAtMs)
		{
			pickerRefreshAtMs = tickCount + 1000;
			FoodOps.FillAvailable(pickerItems);
			if (pickerLabels.Length != pickerItems.Count)
			{
				pickerLabels = new string[pickerItems.Count];
			}
			string text = "  " + Loc.T(L.Safety.Added);
			for (int i = 0; i < pickerItems.Count; i++)
			{
				ConsumableEntry consumableEntry = pickerItems[i];
				string arg = ((consumableEntry.StatusId == 48) ? Loc.T(L.Safety.KindFood) : Loc.T(L.Safety.KindMedicine));
				string arg2 = (IsQueued(configuration, consumableEntry.ItemId) ? text : string.Empty);
				pickerLabels[i] = Loc.T(L.Safety.ItemLabel, consumableEntry.Name, arg, arg2);
			}
		}
	}

	private static bool IsQueued(Configuration configuration, uint itemId)
	{
		List<ConsumableEntry> autoConsumeItems = configuration.AutoConsumeItems;
		for (int i = 0; i < autoConsumeItems.Count; i++)
		{
			if (autoConsumeItems[i].ItemId == itemId)
			{
				return true;
			}
		}
		return false;
	}

	private static string BuffName(uint statusId)
	{
		if (statusId != 48)
		{
			return Loc.T(L.Safety.Medicated);
		}
		return Loc.T(L.Safety.WellFed);
	}

	private static string MissingLabel(uint statusId)
	{
		if (statusId != 48)
		{
			return medicatedMissing;
		}
		return wellFedMissing;
	}

	private static void RefreshBuffLabels()
	{
		if (buffLabelLanguage != Loc.Current)
		{
			buffLabelLanguage = Loc.Current;
			wellFedMissing = Loc.T(L.Safety.NoneInBagShort, Loc.T(L.Safety.WellFed));
			medicatedMissing = Loc.T(L.Safety.NoneInBagShort, Loc.T(L.Safety.Medicated));
		}
	}
}
