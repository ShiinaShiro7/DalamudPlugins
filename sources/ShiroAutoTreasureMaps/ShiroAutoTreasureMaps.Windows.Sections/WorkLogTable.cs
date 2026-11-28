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

internal sealed class WorkLogTable
{
	private readonly record struct Row(string Number, string Zone, string From, bool Portal, string Floor, string Duration, string Rare, DateTime AtUtc);

	private const float PadX = 12f;

	private const float RowPad = 8f;

	private const float CellGap = 10f;

	private const float NumberWidth = 44f;

	private const float PortalWidth = 52f;

	private const float FloorWidth = 56f;

	private const float DurationWidth = 64f;

	private const float ZoneShare = 0.25f;

	private const float FromShare = 0.25f;

	private const string NoValue = "-";

	private readonly List<Row> rows = new List<Row>();

	private int builtRevision = -1;

	private LanguageInfo? builtLanguage;

	private readonly float[] columnEdges = new float[8];

	public void Draw(WorkLog log)
	{
		if (log.Entries.Count == 0)
		{
			string text = Loc.T(L.Work.LogEmpty);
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
		float rowHeight = ImGui.GetTextLineHeight() + RowPad * globalScale;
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
		float num = CellGap * globalScale;
		float num2 = left + PadX * globalScale;
		float num3 = left + width - PadX * globalScale;
		float num4 = num2;
		float num5 = num4 + NumberWidth * globalScale;
		float flex = MathF.Max(0f, num3 - num5 - (PortalWidth + FloorWidth + DurationWidth) * globalScale - 6f * num);
		float zoneW = flex * ZoneShare;
		float fromW = flex * FromShare;
		edges[0] = num4;
		edges[1] = num5;
		edges[2] = num5 + zoneW + num;
		edges[3] = edges[2] + fromW + num;
		edges[4] = edges[3] + PortalWidth * globalScale + num;
		edges[5] = edges[4] + FloorWidth * globalScale + num;
		edges[6] = edges[5] + DurationWidth * globalScale + num;
		edges[7] = num3;
		return edges;
	}

	private static void DrawHeader(float[] columns, float width, float rowHeight)
	{
		float y = ImGui.GetCursorScreenPos().Y + (rowHeight - TextDraw.SmallCapsSize("-").Y) * 0.5f;
		TextDraw.SmallCaps(Loc.T(L.History.LogNumber), new Vector2(columns[0], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.Work.LogColZone), new Vector2(columns[1], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.Work.LogColSender), new Vector2(columns[2], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogPortal), new Vector2(columns[3], y), Styling.TextMuted);
		TextDraw.SmallCaps(Loc.T(L.History.LogFloor), new Vector2(columns[4], y), Styling.TextMuted);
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
		float num = CellGap * globalScale;
		float y = cursorScreenPos.Y + (rowHeight - ImGui.GetTextLineHeight()) * 0.5f;
		TextDraw.At(row.Number, new Vector2(columns[0], y), Styling.TextDim);
		TextDraw.At(TextDraw.Truncate(GameGlyphs.Cover(row.Zone), columns[2] - columns[1] - num), new Vector2(columns[1], y), Styling.TextStrong);
		TextDraw.At(TextDraw.Truncate(GameGlyphs.Cover(row.From), columns[3] - columns[2] - num), new Vector2(columns[2], y), Styling.TextSecondary);
		TextDraw.At(row.Portal ? yes : "-", new Vector2(columns[3], y), row.Portal ? Styling.AccentMint : Styling.TextMuted);
		TextDraw.At(row.Floor, new Vector2(columns[4], y), (row.Floor == "-") ? Styling.TextMuted : Styling.TextStrong);
		TextDraw.At(row.Duration, new Vector2(columns[5], y), (row.Duration == "-") ? Styling.TextMuted : Styling.TextSecondary);
		TextDraw.At(TextDraw.Truncate(row.Rare, columns[7] - columns[6] - num), new Vector2(columns[6], y), (row.Rare == "-") ? Styling.TextMuted : Styling.AccentAmberSoft);
		ImGui.Dummy(vector);
		if (flag)
		{
			using (Tooltip.Begin())
			{
				Tooltip.Text(row.AtUtc.ToLocalTime().ToString("g", Loc.Culture), Styling.TextStrong);
			}
		}
	}

	private void Build(WorkLog log)
	{
		builtRevision = log.Revision;
		builtLanguage = Loc.Current;
		rows.Clear();
		List<WorkLogEntry> entries = log.Entries;
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			WorkLogEntry workLogEntry = entries[num];
			rows.Add(new Row(workLogEntry.Number.ToString(CultureInfo.InvariantCulture), workLogEntry.ZoneName, workLogEntry.Sender, workLogEntry.Portal, FloorText(workLogEntry), DurationText(workLogEntry), RareText(workLogEntry), workLogEntry.AtUtc));
		}
	}

	private static string FloorText(WorkLogEntry entry)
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

	private static string DurationText(WorkLogEntry entry)
	{
		if (entry.Seconds <= 0)
		{
			return "-";
		}
		return Formatting.Elapsed(TimeSpan.FromSeconds(entry.Seconds));
	}

	private static string RareText(WorkLogEntry entry)
	{
		Dictionary<uint, int>? loot = entry.Loot;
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
