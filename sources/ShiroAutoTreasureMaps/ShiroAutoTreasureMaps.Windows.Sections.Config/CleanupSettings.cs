using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Cleanup;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using ECommons.DalamudServices;
using Glasswork.Backend;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Windows.Sections.Config;

internal static class CleanupSettings
{
	private const float SearchWidth = 340f;

	private const int SearchMaxLength = 64;

	private const int MaxResults = 20;

	private const int MaxQuantityLimit = 9999;

	private const string ResultRowId = "##atm_cleanup_result";

	private const string KeptRowId = "##atm_cleanup_kept";

	private const string RareListId = "##atm_cleanup_rare";

	private const string RareNodeId = "###atm_cleanup_rare_head";

	private const float RareChipHeight = 26f;

	private const float RareChipGap = 6f;

	private const float ChipsTopGap = 4f;

	private const float ChipsBottomGap = 6f;

	private static readonly List<uint> results = new List<uint>();

	private static readonly List<string> resultNames = new List<string>();

	private static readonly Dictionary<uint, string> keptNames = new Dictionary<uint, string>();

	private static readonly NumberedTitles keptTitles = new NumberedTitles();

	private static readonly string searchGlyph = FontAwesomeIcon.Search.ToIconString();

	private static readonly string clearGlyph = FontAwesomeIcon.Times.ToIconString();

	private static LanguageInfo? keptNamesLanguage;

	private static string query = string.Empty;

	private static int matchCount;

	private static readonly NumberField.Buffer maxQuantityBuffer = new NumberField.Buffer();

	private static CachedText moreMatchesText;

	private static LanguageInfo? rareLanguage;

	private static string[] sourceNodeLabels = Array.Empty<string>();

	private static string[][] sourceChipIds = Array.Empty<string[]>();

	private static string[] sourceCaptions = Array.Empty<string>();

	private static int[] sourceCaptionKept = Array.Empty<int>();

	private static string[][] sourceItemNames = Array.Empty<string[]>();

	private static uint[][] sourceItemIcons = Array.Empty<uint[]>();

	public static void Draw(Configuration configuration)
	{
		DrawToggleGroup(configuration);
		using ImRaii.StyleDisposable styleDisposable = Motion.PushSection("##atm_cleanup_whitelist_section", configuration.AutoDiscard);
		if (styleDisposable != null)
		{
			DrawWhitelistGroup(configuration);
		}
	}

	private static void DrawToggleGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Cleanup.Group)))
		{
			bool value = configuration.AutoDiscard;
			if (SettingsControls.ToggleRow(Loc.T(L.Cleanup.Enable), Loc.T(L.Cleanup.EnableHelp), "##atm_cleanup_on", ref value))
			{
				SetAutoDiscard(configuration, value);
			}
			SettingsControls.Note(Loc.T(L.Cleanup.Safety), Styling.AccentAmber);
			using (Motion.PushSwitch("##atm_cleanup_body", configuration.AutoDiscard))
			{
				DrawToggleBody(configuration);
			}
		}
		Gw.EndSection();
	}

	private static void DrawToggleBody(Configuration configuration)
	{
		SettingsControls.Note(Loc.T(configuration.AutoDiscard ? L.Cleanup.EnableHelp : L.Cleanup.Off));
		if (configuration.AutoDiscard)
		{
			bool value = configuration.AutoDiscardKeepNotable;
			if (SettingsControls.ToggleRow(Loc.T(L.Cleanup.KeepNotable), Loc.T(L.Cleanup.KeepNotableHelp), "##atm_cleanup_notable", ref value))
			{
				configuration.AutoDiscardKeepNotable = value;
				configuration.SaveDebounced();
			}
			int value2 = configuration.AutoDiscardMaxQuantity;
			if (SettingsControls.NumberRow(Loc.T(L.Cleanup.MaxQuantity), Loc.T(L.Cleanup.MaxQuantityHelp), "##atm_cleanup_max", maxQuantityBuffer, ref value2, 9999, Loc.T(L.Cleanup.MaxQuantityFormat)))
			{
				configuration.AutoDiscardMaxQuantity = value2;
				configuration.SaveDebounced();
				LootCleanup.ApplyLimit();
			}
		}
	}

	private static void SetAutoDiscard(Configuration configuration, bool value)
	{
		configuration.AutoDiscard = value;
		if (!value)
		{
			LootCleanup.Clear();
		}
		configuration.SaveDebounced();
	}

	private static void DrawWhitelistGroup(Configuration configuration)
	{
		if (Gw.BeginSection(Loc.T(L.Cleanup.Whitelist)))
		{
			DrawSearchRow();
			DrawResults();
			SettingsControls.HeaderRow(Loc.T(L.Cleanup.KeptItems), "##atm_cleanup_kept_header", Loc.T(L.Cleanup.KeptItemsHelp));
			DrawKeptList(configuration);
			SettingsControls.HeaderRow(Loc.T(L.Cleanup.Rare), "##atm_cleanup_rare_header", Loc.T(L.Cleanup.RareHelp));
			DrawRareLoot();
		}
		Gw.EndSection();
	}

	private static void DrawSearchRow()
	{
		Gw.BeginRow(Loc.T(L.Cleanup.AddItem), default, "##atm_cleanup_add_row");
		ImGui.SetNextItemWidth(340f * ImGuiHelpers.GlobalScale);
		ImGui.PushID("atm_cleanup_search");
		bool flag = Gw.TextField(ref query, Loc.T(L.Cleanup.SearchHint), default, 64, password: false, searchGlyph);
		ImGui.PopID();
		Gw.TooltipFor(ImGui.IsItemHovered() && !ImGui.IsItemActive(), Loc.T(L.Cleanup.AddItemHelp));
		if (query.Length > 0)
		{
			ImGui.SameLine();
			if (Gw.IconButton(clearGlyph, ButtonStyle.Plain, ButtonSize.Small, default, Styling.ToGlasswork(Styling.TextDim)))
			{
				query = string.Empty;
				flag = true;
			}
		}
		Gw.EndRow();
		if (flag)
		{
			Search();
		}
	}

	private static void DrawResults()
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return;
		}
		if (results.Count == 0)
		{
			SettingsControls.Note(Loc.T(L.Cleanup.NoMatch));
			return;
		}
		uint num = 0u;
		for (int i = 0; i < results.Count; i++)
		{
			uint num2 = results[i];
			ImGui.PushID(i);
			Gw.BeginRow(resultNames[i], default, "##atm_cleanup_result");
			if (LootCleanup.IsKept(num2))
			{
				ListRows.Status(Loc.T(L.Safety.AlreadyAdded), Styling.TextMuted);
			}
			else if (Gw.Button(Loc.T(L.Safety.Add), ButtonStyle.Tinted, ButtonSize.Small, default, 0f, Styling.ToGlasswork(Styling.AccentMint)))
			{
				num = num2;
			}
			Gw.EndRow();
			ImGui.PopID();
		}
		if (matchCount > results.Count)
		{
			SettingsControls.Note(moreMatchesText.Get(matchCount - results.Count, (long more) => Loc.Plural(L.Cleanup.MoreMatches, (int)more)));
		}
		if (num != 0)
		{
			LootCleanup.AddToWhitelist(num);
		}
	}

	private static void Search()
	{
		matchCount = ItemSearch.Find(query, results, 20);
		resultNames.Clear();
		for (int i = 0; i < results.Count; i++)
		{
			resultNames.Add(Loc.T(L.Cleanup.ResultLabel, NotableLoot.Name(results[i]), results[i]));
		}
	}

	private static string KeptName(uint itemId)
	{
		if (keptNamesLanguage != Loc.Current)
		{
			keptNames.Clear();
			keptNamesLanguage = Loc.Current;
		}
		if (!keptNames.TryGetValue(itemId, out string value))
		{
			value = NotableLoot.Name(itemId);
			keptNames[itemId] = value;
		}
		return value;
	}

	private static void DrawKeptList(Configuration configuration)
	{
		List<uint> autoDiscardKeep = configuration.AutoDiscardKeep;
		if (autoDiscardKeep.Count == 0)
		{
			SettingsControls.Note(Loc.T(L.Cleanup.NoKept));
			return;
		}
		int num = -1;
		for (int i = 0; i < autoDiscardKeep.Count; i++)
		{
			ImGui.PushID(i);
			Gw.BeginRow(keptTitles.Of(i, KeptName(autoDiscardKeep[i])), default, "##atm_cleanup_kept");
			if (ListRows.RemoveButton(Loc.T(L.Safety.Remove)))
			{
				num = i;
			}
			Gw.EndRow();
			ImGui.PopID();
		}
		if (num >= 0)
		{
			LootCleanup.RemoveFromWhitelist(autoDiscardKeep[num]);
		}
	}

	private static void DrawRareLoot()
	{
		SettingsControls.Note(Loc.T(L.Cleanup.RareWarning), Styling.AccentAmber);
		BuildRareNames();
		ReadOnlySpan<RareLoot.Source> sources = RareLoot.Sources;
		uint num = 0u;
		for (int i = 0; i < sources.Length; i++)
		{
			uint[] items = sources[i].Items;
			int num2 = 0;
			for (int j = 0; j < items.Length; j++)
			{
				if (KeptChip(items[j]))
				{
					num2++;
				}
			}
			if (sourceCaptionKept[i] != num2)
			{
				sourceCaptionKept[i] = num2;
				sourceCaptions[i] = Loc.T(L.Cleanup.RareKept, num2, items.Length);
			}
			if (Gw.TreeNode(sourceNodeLabels[i], defaultOpen: false, default, sourceCaptions[i]))
			{
				uint num3 = DrawRareChips(i, items, sourceItemNames[i], sourceItemIcons[i]);
				if (num3 != 0)
				{
					num = num3;
				}
				Gw.TreePop();
			}
		}
		if (num != 0)
		{
			LootCleanup.SetRareKept(num, !LootCleanup.KeepsRare(num));
		}
	}

	private static uint DrawRareChips(int sourceIndex, uint[] items, string[] names, uint[] icons)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 6f * globalScale;
		Styling.VSpace(4f);
		uint result = 0u;
		using (ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(num, num)))
		{
			float cursorPosX = ImGui.GetCursorPosX();
			float num2 = cursorPosX + ImGui.GetContentRegionAvail().X;
			float num3 = cursorPosX;
			for (int i = 0; i < items.Length; i++)
			{
				float num4 = ItemChip.Width(names[i], 26f);
				if (i > 0 && num3 + num + num4 <= num2)
				{
					ImGui.SameLine();
					num3 += num + num4;
				}
				else
				{
					num3 = cursorPosX + num4;
				}
				if (ItemChip.Draw(sourceChipIds[sourceIndex][i], names[i], Styling.AccentMint, KeptChip(items[i]), 26f, icons[i]))
				{
					result = items[i];
				}
				if (ImGui.IsItemHovered())
				{
					ItemTooltip.Hover(items[i]);
				}
			}
		}
		Styling.VSpace(6f);
		return result;
	}

	private static void BuildRareNames()
	{
		if (rareLanguage == Loc.Current)
		{
			return;
		}
		rareLanguage = Loc.Current;
		ReadOnlySpan<RareLoot.Source> sources = RareLoot.Sources;
		sourceNodeLabels = new string[sources.Length];
		sourceItemNames = new string[sources.Length][];
		sourceItemIcons = new uint[sources.Length][];
		sourceChipIds = new string[sources.Length][];
		sourceCaptions = new string[sources.Length];
		sourceCaptionKept = new int[sources.Length];
		for (int i = 0; i < sources.Length; i++)
		{
			RareLoot.Source source = sources[i];
			string value = (source.IsDungeon ? DutyName(source.ContentFinderConditionId) : NotableLoot.Name(source.MapItemId));
			sourceNodeLabels[i] = $"{value}{"###atm_cleanup_rare_head"}{i}";
			sourceCaptionKept[i] = -1;
			string[] array = new string[source.Items.Length];
			uint[] array2 = new uint[source.Items.Length];
			string[] array3 = new string[source.Items.Length];
			for (int j = 0; j < array.Length; j++)
			{
				array[j] = NotableLoot.Name(source.Items[j]);
				array2[j] = ItemIcon.IdOf(source.Items[j]);
				array3[j] = $"{"##atm_cleanup_rare"}_{i}_{j}";
			}
			sourceItemNames[i] = array;
			sourceItemIcons[i] = array2;
			sourceChipIds[i] = array3;
		}
	}

	private static bool KeptChip(uint itemId)
	{
		if (!LootCleanup.KeepsRare(itemId))
		{
			return LootCleanup.OnWhitelist(itemId);
		}
		return true;
	}

	private static string DutyName(uint contentFinderConditionId)
	{
		string text = Svc.Data.GetExcelSheet<ContentFinderCondition>().GetRowOrDefault(contentFinderConditionId)?.Name.ExtractText();
		if (string.IsNullOrEmpty(text))
		{
			return contentFinderConditionId.ToString(Loc.Culture);
		}
		ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(char.ToUpper(text[0], Loc.Culture));
		string text2 = text;
		return GameGlyphs.Cover(string.Concat(readOnlySpan, text2.Substring(1, text2.Length - 1)));
	}
}
