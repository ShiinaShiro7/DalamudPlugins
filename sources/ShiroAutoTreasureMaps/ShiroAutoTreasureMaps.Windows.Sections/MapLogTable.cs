using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal sealed class MapLogTable
{
	private readonly record struct Row(string Number, string Map, bool Portal, string Floor, bool Bottom, int Deaths, string DeathsText, string Duration, string Loot, DateTime AtUtc);

	private const float PadX = 12f;

	private const float RowPad = 8f;

	private const float CellGap = 10f;

	private const float NumberWidth = 44f;

	private const float FlagWidth = 52f;

	private const float DurationWidth = 64f;

	private const float MapShare = 0.3f;

	private const string NoValue = "-";

	private readonly List<Row> rows = new List<Row>();

	private int builtRevision = -1;

	private LanguageInfo? builtLanguage;

	private readonly float[] columnEdges = new float[8];

	public void Draw(MapLog log)
	{
		if (log.Entries.Count == 0)
		{
			string text = Loc.T(L.History.NoMapLog);
			float x = ImGui.GetContentRegionAvail().X;
			TextDraw.Wrapped(text, ImGui.GetCursorScreenPos(), x, Styling.TextMuted);
			ImGui.Dummy(new Vector2(x, TextDraw.MeasureWrapped(text, x).Y));
			return;
		}
		if (log.Revision != builtRevision || builtLanguage != Loc.Current)
		{
			Build(log);
		}
		float globalScale = ImGuiHelpers.GlobalScale;
		float x2 = ImGui.GetContentRegionAvail().X;
		float rowHeight = ImGui.GetTextLineHeight() + 8f * globalScale;
		float[] columns = Columns(columnEdges, ImGui.GetCursorScreenPos().X, x2);
		DrawHeader(columns, x2, rowHeight);
		string yes = Loc.T(L.History.LogYes);
		for (int i = 0; i < rows.Count; i++)
		{
			DrawRow(rows[i], i, columns, x2, rowHeight, yes);
		}
	}

	private static float[] Columns(float[] edges, float left, float width)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 10f * globalScale;
		float num2 = left + 12f * globalScale;
		float num3 = left + width - 12f * globalScale;
		float num4 = num2;
		float num5 = num4 + 44f * globalScale;
		float num6 = num5 + MathF.Max(120f * globalScale, (num3 - num5) * 0.3f) + num;
		float num7 = num6 + 52f * globalScale + num;
		float num8 = num7 + 52f * globalScale + num;
		float num9 = num8 + 52f * globalScale + num;
		float num10 = num9 + 64f * globalScale + num;
		edges[0] = num4;
		edges[1] = num5;
		edges[2] = num6;
		edges[3] = num7;
		edges[4] = num8;
		edges[5] = num9;
		edges[6] = num10;
		edges[7] = num3;
		return edges;
	}

	private static void DrawHeader(float[] columns, float width, float rowHeight)
	{
		float y = ImGui.GetCursorScreenPos().Y + (rowHeight - TextDraw.SmallCapsSize("-").Y) * 0.5f;
		TextDraw.SmallCaps(Loc.T(L.History.LogNumber), new Vector2(columns[0], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogMap), new Vector2(columns[1], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogPortal), new Vector2(columns[2], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogFloor), new Vector2(columns[3], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogDeaths), new Vector2(columns[4], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogDuration), new Vector2(columns[5], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogLoot), new Vector2(columns[6], y), Styling.TextMuted);
		ImGui.Dummy(new Vector2(width, rowHeight));
	}

	private static void DrawRow(in Row row, int index, float[] columns, float width, float rowHeight, string yes)
	{
		Vector2 vector = new Vector2(width, rowHeight);
		if (!ImGui.IsRectVisible(vector))
		{
			ImGui.Dummy(vector);
			return;
		}
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		bool flag = Hit.HoveringRect(cursorScreenPos, max);
		if ((index % 2 == 0) | flag)
		{
			Vector4 color = (flag ? Styling.WithAlpha(Styling.Surface3, 0.6f) : Styling.WithAlpha(Styling.Surface0, 0.55f));
			Paint.Fill(ImGui.GetWindowDrawList(), cursorScreenPos, max, color, 6f * globalScale);
		}
		float num = 10f * globalScale;
		float y = cursorScreenPos.Y + (rowHeight - ImGui.GetTextLineHeight()) * 0.5f;
		TextDraw.At(row.Number, new Vector2(columns[0], y), Styling.TextDim);
		TextDraw.At(TextDraw.Truncate(row.Map, columns[2] - columns[1] - num), new Vector2(columns[1], y), Styling.TextStrong);
		TextDraw.At(row.Portal ? yes : "-", new Vector2(columns[2], y), row.Portal ? Styling.AccentMint : Styling.TextMuted);
		string floor = row.Floor;
		Vector2 pos = new Vector2(columns[3], y);
		Vector4 color2;
		if (row.Floor == "-")
		{
			color2 = Styling.TextMuted;
		}
		else
		{
			color2 = (row.Bottom ? Styling.AccentMint : Styling.TextStrong);
		}
		TextDraw.At(floor, pos, color2);
		TextDraw.At(row.DeathsText, new Vector2(columns[4], y), (row.Deaths > 0) ? Styling.AccentRose : Styling.TextMuted);
		TextDraw.At(row.Duration, new Vector2(columns[5], y), (row.Duration == "-") ? Styling.TextMuted : Styling.TextSecondary);
		string text = TextDraw.Truncate(row.Loot, columns[7] - columns[6]);
		TextDraw.At(text, new Vector2(columns[6], y), (row.Loot == "-") ? Styling.TextMuted : Styling.AccentAmberSoft);
		ImGui.Dummy(vector);
		if (!flag)
		{
			return;
		}
		using (Tooltip.Begin())
		{
			Tooltip.Text(row.AtUtc.ToLocalTime().ToString("g", Loc.Culture), Styling.TextStrong);
			if ((object)text != row.Loot)
			{
				Tooltip.Text(row.Loot, Styling.AccentAmberSoft);
			}
		}
	}

	private void Build(MapLog log)
	{
		builtRevision = log.Revision;
		builtLanguage = Loc.Current;
		rows.Clear();
		List<MapLogEntry> entries = log.Entries;
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			MapLogEntry mapLogEntry = entries[num];
			rows.Add(new Row(mapLogEntry.Number.ToString(CultureInfo.InvariantCulture), NotableLoot.Name(mapLogEntry.MapItemId), mapLogEntry.Portal, FloorText(mapLogEntry), mapLogEntry.Rounds > 0 && mapLogEntry.Floor >= mapLogEntry.Rounds, mapLogEntry.Deaths, mapLogEntry.Deaths.ToString(Loc.Culture), DurationText(mapLogEntry), LootText(mapLogEntry), mapLogEntry.AtUtc));
		}
	}

	private static string FloorText(MapLogEntry entry)
	{
		if (entry.Floor <= 0)
		{
			return "-";
		}
		string text = entry.Floor.ToString(Loc.Culture);
		if (entry.Rounds <= 0)
		{
			return text;
		}
		return text + "/" + entry.Rounds.ToString(Loc.Culture);
	}

	private static string DurationText(MapLogEntry entry)
	{
		if (entry.Seconds <= 0)
		{
			return "-";
		}
		return Formatting.Elapsed(TimeSpan.FromSeconds(entry.Seconds));
	}

	private static string LootText(MapLogEntry entry)
	{
		Dictionary<uint, int> loot = entry.Loot;
		if (loot == null || loot.Count <= 0)
		{
			return "-";
		}
		List<string> list = new List<string>(loot.Count);
		foreach (var (itemId, arg) in loot)
		{
			list.Add(Loc.T(L.History.LogLootItem, NotableLoot.Name(itemId), arg));
		}
		return string.Join(Loc.T(L.History.LogLootSeparator), list);
	}
}
