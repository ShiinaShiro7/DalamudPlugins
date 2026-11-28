using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class MapBagCard
{
	private const float PadX = 18f;

	private const float PadY = 14f;

	private const float RowHeight = 28f;

	private const float IconColumn = 26f;

	private const float BadgeGap = 10f;

	private const float LabelGap = 10f;

	private const float SectionGap = 12f;

	private const string ButtonId = "##atm_decipher_next";

	private const string BuyButtonId = "##atm_buy_map";

	private const string CountPrefix = "×";

	private static readonly Dictionary<int, string> countLabels = new Dictionary<int, string>();

	private static CachedText hint;

	public static void Draw(Plugin plugin)
	{
		TreasureCatalog catalog = plugin.Catalog;
		Configuration configuration = plugin.Configuration;
		ReadOnlySpan<OwnedMap> readOnlySpan = MapBag.Read(catalog);
		DecipherIssue decipherIssue = DecipherReadiness.PickNext(catalog, configuration, out var pick);
		DecipherIssue decipherIssue2 = DecipherReadiness.Blocker(plugin);
		DecipherIssue issue = ((decipherIssue2 != DecipherIssue.None) ? decipherIssue2 : decipherIssue);
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = MathF.Max(28f * globalScale, ImGui.GetTextLineHeight());
		int num2 = Math.Max(readOnlySpan.Length, 1);
		float num3 = 30f * globalScale;
		float num4 = 12f * globalScale;
		float num5 = 14f * globalScale;
		Vector2 vector = new Vector2(x, num5 + num * (float)num2 + num4 * 2f + num3 + DailyMapLine.Height() + num5);
		Vector2 max = cursorScreenPos + vector;
		Paint.Card(windowDrawList, cursorScreenPos, max, 12f * globalScale, Styling.AccentNebula, 0.04f);
		float num6 = cursorScreenPos.X + 18f * globalScale;
		float num7 = max.X - 18f * globalScale;
		float num8 = cursorScreenPos.Y + num5;
		if (readOnlySpan.IsEmpty)
		{
			DrawEmptyRow(num6, num7, num8, num);
		}
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			DrawRow(windowDrawList, configuration, in readOnlySpan[i], num6, num7, num8 + num * (float)i, num);
		}
		num8 += num * (float)num2 + num4;
		Paint.Hairline(windowDrawList, new Vector2(num6, num8), new Vector2(num7, num8));
		DrawFooter(plugin, issue, decipherIssue, in pick, num6, num7, num8 + num4, num3);
		DailyMapLine.Draw(plugin, num6, num7, num8 + num4 + num3);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(vector);
	}

	private static void DrawRow(ImDrawListPtr drawList, Configuration configuration, in OwnedMap map, float left, float right, float top, float rowHeight)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = top + rowHeight * 0.5f;
		MapTierState mapTierState = MapTierRules.StateOf(configuration, map.Tier);
		bool flag = mapTierState == MapTierState.Enabled;
		float num2 = Badge.Draw(drawList, StateLabel(mapTierState), StateColor(mapTierState), right, num);
		string text = CountLabel(map.Count);
		Vector2 vector = TextDraw.Measure(text);
		float num3 = right - num2 - 10f * globalScale - vector.X;
		TextDraw.At(text, new Vector2(num3, num - vector.Y * 0.5f), Styling.TextSecondary);
		TextDraw.Icon(FontAwesomeIcon.Scroll, new Vector2(left, num - TextDraw.IconSize(FontAwesomeIcon.Scroll).Y * 0.5f), flag ? Styling.AccentGlowSoft : Styling.TextMuted);
		float num4 = left + 26f * globalScale;
		string text2 = TextDraw.Truncate(map.Tier.Name, num3 - 10f * globalScale - num4);
		TextDraw.At(text2, new Vector2(num4, num - TextDraw.Measure(text2).Y * 0.5f), flag ? Styling.TextStrong : Styling.TextDim);
	}

	private static void DrawEmptyRow(float left, float right, float top, float rowHeight)
	{
		string text = TextDraw.Truncate(Loc.T(L.Decipher.NoMaps), right - left);
		TextDraw.At(text, new Vector2(left, top + (rowHeight - TextDraw.Measure(text).Y) * 0.5f), Styling.TextMuted);
	}

	private static void DrawFooter(Plugin plugin, DecipherIssue issue, DecipherIssue pickIssue, in OwnedMap next, float left, float right, float top, float buttonHeight)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string label = Loc.T(L.Maps.DecipherNext);
		float num = right - PillButton.Width(label, FontAwesomeIcon.Magic);
		float num2 = top + buttonHeight * 0.5f;
		bool marketBuyingEnabled = plugin.Configuration.MarketBuyingEnabled;
		string label2 = Loc.T(L.Market.BuyMap);
		float num3 = (marketBuyingEnabled ? (num - 10f * globalScale - PillButton.Width(label2, FontAwesomeIcon.Coins)) : num);
		float num4 = num3 - 10f * globalScale;
		switch (pickIssue)
		{
		case DecipherIssue.None:
		{
			string label3 = Loc.T(L.Maps.Next);
			Vector2 vector = TextDraw.SmallCapsSize(label3);
			TextDraw.SmallCaps(label3, new Vector2(left, num2 - vector.Y * 0.5f), Styling.TextMuted);
			float num5 = left + vector.X + 10f * globalScale;
			string text2 = TextDraw.Truncate(next.Tier.Name, num4 - num5);
			TextDraw.At(text2, new Vector2(num5, num2 - TextDraw.Measure(text2).Y * 0.5f), Styling.TextSecondary);
			break;
		}
		case DecipherIssue.NoEnabledMaps:
		{
			string text = TextDraw.Truncate(Loc.T(DecipherIssues.Reason(pickIssue)), num4 - left);
			TextDraw.At(text, new Vector2(left, num2 - TextDraw.Measure(text).Y * 0.5f), Styling.AccentAmberSoft);
			break;
		}
		}
		if (marketBuyingEnabled)
		{
			DrawBuyButton(plugin, label2, num3, num - 10f * globalScale, top, buttonHeight);
		}
		bool flag = issue == DecipherIssue.None;
		ImGui.SetCursorScreenPos(new Vector2(num, top));
		if (PillButton.Draw("##atm_decipher_next", label, Styling.AccentGlow, PillButton.Emphasis.Filled, FontAwesomeIcon.Magic, flag, 30f, flag ? Hint(next.Tier.Rank) : null))
		{
			AutoDecipher.StartNext(plugin);
		}
		if (!flag && Hit.HoveringRect(new Vector2(num, top), new Vector2(right, top + buttonHeight)))
		{
			Tooltip.Show(Loc.T(DecipherIssues.Reason(issue)));
		}
	}

	private static void DrawBuyButton(Plugin plugin, string label, float left, float right, float top, float buttonHeight)
	{
		LocString entry = AutoBuyMap.Refusal(plugin, 0);
		bool flag = entry.Key == null;
		ImGui.SetCursorScreenPos(new Vector2(left, top));
		if (PillButton.Draw("##atm_buy_map", label, Styling.AccentAmber, PillButton.Emphasis.Tinted, FontAwesomeIcon.Coins, flag, 30f, flag ? Loc.T(L.Market.BuyMapHint) : null))
		{
			AutoBuyMap.Start(plugin, 0);
		}
		if (!flag && Hit.HoveringRect(new Vector2(left, top), new Vector2(right, top + buttonHeight)))
		{
			Tooltip.Show(Loc.T(entry));
		}
	}

	private static string Hint(byte rank)
	{
		return hint.Get(rank, (long key) => Loc.T(L.Maps.DecipherNextHint, NameOf((uint)key)));
	}

	private static string NameOf(uint rank)
	{
		if (!Plugin.Instance.Catalog.TryGetByRank(rank, out var tier))
		{
			return string.Empty;
		}
		return tier.Name;
	}

	private static string CountLabel(int count)
	{
		if (countLabels.TryGetValue(count, out string value))
		{
			return value;
		}
		value = "×" + count.ToString(CultureInfo.InvariantCulture);
		countLabels[count] = value;
		return value;
	}

	private static string StateLabel(MapTierState state)
	{
		return state switch
		{
			MapTierState.Enabled => Loc.T(L.Maps.StateEnabled), 
			MapTierState.Disabled => Loc.T(L.Maps.StateDisabled), 
			_ => Loc.T(L.Maps.StateLocked), 
		};
	}

	private static Vector4 StateColor(MapTierState state)
	{
		return state switch
		{
			MapTierState.Enabled => Styling.AccentMint, 
			MapTierState.Disabled => Styling.TextMuted, 
			_ => Styling.AccentBlue, 
		};
	}
}
