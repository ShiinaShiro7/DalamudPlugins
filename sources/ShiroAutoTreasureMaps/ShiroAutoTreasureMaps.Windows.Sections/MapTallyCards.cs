using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal sealed class MapTallyCards
{
	private sealed record Card(uint MapItemId, string Name, string Worth, bool Priced, string Summary, ItemLine[] Items);

	private readonly record struct ItemLine(string Label, string Value, bool Gained);

	private const float PadX = 14f;

	private const float PadY = 10f;

	private const float LineGap = 4f;

	private const float CardGap = 8f;

	private const float ChevronGap = 6f;

	private const int ItemColumns = 2;

	private const string TallyId = "##atm_tally";

	private readonly List<Card> cards = new List<Card>();

	private readonly HashSet<uint> expanded = new HashSet<uint>();

	private int builtRevision = -1;

	private int builtPriceRevision = -1;

	private LanguageInfo? builtLanguage;

	private string pricesCaption = string.Empty;

	public void Draw(Dictionary<uint, MapTally> tallies, int revision)
	{
		if (tallies.Count == 0)
		{
			return;
		}
		LootPrices.Want();
		if (revision != builtRevision || LootPrices.Revision != builtPriceRevision || builtLanguage != Loc.Current)
		{
			Build(tallies);
			builtRevision = revision;
			builtPriceRevision = LootPrices.Revision;
			builtLanguage = Loc.Current;
		}
		DrawTitle();
		for (int i = 0; i < cards.Count; i++)
		{
			if (i > 0)
			{
				Styling.VSpace(8f);
			}
			DrawCard(cards[i]);
		}
	}

	private void DrawTitle()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		string label = Loc.T(L.Stats.Title);
		Vector2 vector = TextDraw.SectionTitleSize(label);
		TextDraw.SectionTitle(label, cursorScreenPos, Styling.TextStrong);
		using (Fonts.PushCaption())
		{
			string text = TextDraw.Truncate(pricesCaption, x - vector.X - 16f * globalScale);
			TextDraw.Right(text, cursorScreenPos.X + x, cursorScreenPos.Y + vector.Y - TextDraw.Measure(text).Y, Styling.TextMuted);
		}
		ImGui.Dummy(new Vector2(x, vector.Y + 8f * globalScale));
	}

	private void DrawCard(Card card)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float textLineHeight = ImGui.GetTextLineHeight();
		float textLineHeight2;
		using (Fonts.PushCaption())
		{
			textLineHeight2 = ImGui.GetTextLineHeight();
		}
		bool flag = card.Items.Length != 0;
		bool flag2 = flag && expanded.Contains(card.MapItemId);
		int num = (flag2 ? ((card.Items.Length + 2 - 1) / 2) : 0);
		float num2 = 4f * globalScale;
		float num3 = ((num > 0) ? (num2 + (float)num * (textLineHeight + num2)) : 0f);
		float num4 = 20f * globalScale + textLineHeight + num2 + textLineHeight2;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, num4 + num3);
		if (!ImGui.IsRectVisible(vector))
		{
			ImGui.Dummy(vector);
			return;
		}
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		float amount = 0f;
		if (flag)
		{
			ImGui.PushID((int)card.MapItemId);
			Hit.Result result = Hit.Area("##atm_tally", new Vector2(vector.X, num4));
			amount = Motion.Hover(Motion.Key("##atm_tally"), result.Hovered);
			ImGui.PopID();
			if (result.Clicked && !expanded.Remove(card.MapItemId))
			{
				expanded.Add(card.MapItemId);
			}
			ImGui.SetCursorScreenPos(cursorScreenPos);
		}
		Paint.Tile(ImGui.GetWindowDrawList(), cursorScreenPos, max, 10f * globalScale, Styling.AccentAmber, 0.03f);
		float num5 = 14f * globalScale;
		float num6 = cursorScreenPos.X + num5;
		float num7 = max.X - num5;
		float num8 = cursorScreenPos.Y + 10f * globalScale;
		float num9 = ((card.Worth.Length > 0) ? (TextDraw.Measure(card.Worth).X + 12f * globalScale) : 0f);
		if (card.Worth.Length > 0)
		{
			TextDraw.Right(card.Worth, num7, num8, card.Priced ? Styling.AccentAmber : Styling.TextMuted);
		}
		FontAwesomeIcon icon = (flag2 ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight);
		Vector2 vector2 = (flag ? TextDraw.IconSize(icon) : Vector2.Zero);
		float num10 = (flag ? (vector2.X + 6f * globalScale) : 0f);
		string text = TextDraw.Truncate(card.Name, num7 - num6 - num9 - num10);
		TextDraw.At(text, new Vector2(num6, num8), Styling.TextStrong);
		if (flag)
		{
			Vector2 pos = new Vector2(num6 + TextDraw.Measure(text).X + 6f * globalScale, num8 + (textLineHeight - vector2.Y) * 0.5f);
			TextDraw.Icon(icon, pos, Vector4.Lerp(Styling.TextDim, Styling.TextStrong, amount));
		}
		num8 += textLineHeight + num2;
		using (Fonts.PushCaption())
		{
			TextDraw.At(TextDraw.Truncate(card.Summary, num7 - num6), new Vector2(num6, num8), Styling.TextDim);
		}
		num8 += textLineHeight2 + num2 * 2f;
		float num11 = 16f * globalScale;
		float num12 = (num7 - num6 - num11 * 1f) / 2f;
		int num13 = 0;
		while (flag2 && num13 < card.Items.Length)
		{
			ItemLine itemLine = card.Items[num13];
			float num14 = num6 + (float)(num13 % 2) * (num12 + num11);
			float y = num8 + (float)(num13 / 2) * (textLineHeight + num2);
			float num15 = ((itemLine.Value.Length > 0) ? (TextDraw.Measure(itemLine.Value).X + 8f * globalScale) : 0f);
			TextDraw.At(TextDraw.Truncate(itemLine.Label, num12 - num15), new Vector2(num14, y), itemLine.Gained ? Styling.AccentAmberSoft : Styling.TextMuted);
			if (itemLine.Value.Length > 0)
			{
				TextDraw.Right(itemLine.Value, num14 + num12, y, Styling.TextDim);
			}
			num13++;
		}
		ImGui.Dummy(vector);
	}

	private void Build(Dictionary<uint, MapTally> tallies)
	{
		ref string reference = ref pricesCaption;
		string text;
		if (LootPrices.Enabled)
		{
			text = (LootPrices.Loaded ? Loc.T(L.Stats.Prices, LootPrices.DataCenter) : Loc.T(L.Stats.PricesLoading));
		}
		else
		{
			text = Loc.T(L.Stats.PricesOff);
		}
		reference = text;
		cards.Clear();
		TreasureCatalog catalog = Plugin.Instance.Catalog;
		List<(byte, uint, MapTally)> list = new List<(byte, uint, MapTally)>(tallies.Count);
		foreach (var (num2, item) in tallies)
		{
			list.Add(((byte)(catalog.TryGetByTimewornItem(num2, out var tier) ? tier.Rank : 0), num2, item));
		}
		list.Sort(((byte Rank, uint MapItemId, MapTally Tally) first, (byte Rank, uint MapItemId, MapTally Tally) second) => (first.Rank == second.Rank) ? first.MapItemId.CompareTo(second.MapItemId) : second.Rank.CompareTo(first.Rank));
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			cards.Add(BuildCard(list[num3].Item2, list[num3].Item3));
		}
	}

	private static Card BuildCard(uint mapItemId, MapTally tally)
	{
		List<string> list = new List<string> { Loc.Plural(L.Stats.Maps, tally.Maps) };
		if (tally.Dungeons > 0)
		{
			list.Add(Loc.Plural(L.Stats.Dungeons, tally.Dungeons));
			List<int> list2 = tally.Floors.Keys.ToList();
			list2.Sort();
			for (int i = 0; i < list2.Count; i++)
			{
				list.Add(Loc.T(L.Stats.Floor, list2[i], tally.Floors[list2[i]]));
			}
		}
		ReadOnlySpan<uint> readOnlySpan = RareLoot.For(mapItemId);
		List<ItemLine> list3 = new List<ItemLine>();
		for (int j = 0; j < readOnlySpan.Length; j++)
		{
			uint num = readOnlySpan[j];
			int valueOrDefault = tally.Items.GetValueOrDefault(num);
			if (valueOrDefault > 0)
			{
				int num2 = LootPrices.Of(num);
				string value = ((num2 > 0) ? ((long)num2 * (long)valueOrDefault).ToString("N0", Loc.Culture) : string.Empty);
				list3.Add(new ItemLine(Loc.T(L.Run.TooltipItem, NotableLoot.Name(num), valueOrDefault), value, Gained: true));
			}
		}
		long num3 = LootPrices.ValueOf(tally.Items);
		bool flag = num3 > 0;
		string worth = ((readOnlySpan.Length == 0) ? string.Empty : Loc.T(L.Stats.Worth, flag ? num3.ToString("N0", Loc.Culture) : "-"));
		return new Card(mapItemId, NotableLoot.Name(mapItemId), worth, flag, string.Join("  ·  ", list), list3.ToArray());
	}
}
