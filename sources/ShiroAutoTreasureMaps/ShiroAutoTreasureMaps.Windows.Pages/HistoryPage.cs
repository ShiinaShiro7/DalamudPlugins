using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using ShiroAutoTreasureMaps.Windows.Sections;
using ShiroAutoTreasureMaps.Windows.Sections.Config;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class HistoryPage
{
	private enum ListView
	{
		Runs,
		MapLog,
		WorkLog
	}

	private const int ChartRuns = 24;

	private const int TileCount = 5;

	private const float PadX = 14f;

	private const float MetricWidth = 64f;

	private const float IconColumn = 18f;

	private const float ConfirmSlide = 12f;

	private const string NoValue = "-";

	private const float BadgeGap = 6f;

	private static readonly LocString[] ListNames = new LocString[3]
	{
		L.History.RecentRuns,
		L.History.MapLogTab,
		L.Work.LogTitle
	};

	private static readonly string[] listLabels = new string[ListNames.Length];

	private readonly MapTallyCards tallyCards = new MapTallyCards();

	private readonly MapLogTable mapLogTable = new MapLogTable();

	private readonly WorkLogTable workLogTable = new WorkLogTable();

	private ListView listView;

	private bool confirmClear;

	private CachedText mapsText;

	private CachedText costText;

	private CachedText revenueText;

	private CachedText netText;

	private CachedText portalsText;

	private CachedText tomestonesText;

	private CachedText runsText;

	private CachedText perMapText;

	private Dictionary<uint, MapTally> combinedTallies = new Dictionary<uint, MapTally>();

	private int talliesRevision;

	private int builtHistoryRevision = -1;

	private TreasureSession? builtSession;

	private int builtTallyRevision = -1;

	public void Draw(Plugin plugin)
	{
		RunHistory history = plugin.History;
		TreasureSession session = LiveSession(plugin.Controller);
		RunHistory.LifetimeTotals totals = WithSession(history.Lifetime, session);
		string subtitle = ((totals.Runs == 0) ? Loc.T(L.History.Empty) : Loc.Plural(L.History.Summary, totals.Runs, Formatting.Elapsed(totals.Duration), totals.MapsPerHour.ToString("F1", Loc.Culture)));
		PageHeader.Draw(Loc.T(L.History.Title), subtitle);
		Dictionary<uint, MapTally> dictionary = Tallies(history, session);
		MapLog mapLog = plugin.MapLog;
		WorkLog workLog = plugin.WorkLog;
		DrawLifetime(totals, LootPrices.ValueOf(dictionary), LoggedPortals(mapLog, workLog));
		Styling.VSpace(14f);
		if (totals.Runs == 0 && mapLog.Entries.Count == 0 && workLog.Entries.Count == 0)
		{
			DrawEmptyState();
			return;
		}
		if (dictionary.Count > 0)
		{
			tallyCards.Draw(dictionary, talliesRevision);
			Styling.VSpace(14f);
		}
		if (history.Records.Count > 0)
		{
			Label(Loc.T(L.History.MapsPerRun));
			DrawChart(history);
			Styling.VSpace(12f);
		}
		DrawListSwitch();
		Styling.VSpace(10f);
		if (listView == ListView.MapLog)
		{
			mapLogTable.Draw(mapLog);
		}
		else if (listView == ListView.WorkLog)
		{
			workLogTable.Draw(workLog);
		}
		else
		{
			List<RunRecord> records = history.Records;
			for (int i = 0; i < records.Count; i++)
			{
				DrawRow(records[i], i);
				Styling.VSpace(2f);
			}
		}
		Styling.VSpace(8f);
		DrawClearControl(history, mapLog, workLog);
	}

	private static TreasureSession? LiveSession(TreasureController controller)
	{
		TreasureSession sessionSnapshot = controller.SessionSnapshot;
		if (sessionSnapshot == null || sessionSnapshot.Recorded || sessionSnapshot.DidNothing)
		{
			return null;
		}
		return sessionSnapshot;
	}

	private static RunHistory.LifetimeTotals WithSession(RunHistory.LifetimeTotals totals, TreasureSession? session)
	{
		if (session == null)
		{
			return totals;
		}
		totals.Runs++;
		totals.Maps += session.MapsCompleted;
		totals.MapsRun += session.MapsRun;
		totals.GilLooted += session.Gil;
		totals.GilSpent += session.GilSpentOnMaps;
		totals.Tomestones += session.Tomestones;
		totals.Seconds += session.Elapsed.TotalSeconds;
		return totals;
	}

	private Dictionary<uint, MapTally> Tallies(RunHistory history, TreasureSession? session)
	{
		int num = session?.TallyRevision ?? (-1);
		if (history.Revision == builtHistoryRevision && session == builtSession && num == builtTallyRevision)
		{
			return combinedTallies;
		}
		builtHistoryRevision = history.Revision;
		builtSession = session;
		builtTallyRevision = num;
		talliesRevision++;
		if (session == null || session.Tallies.Count == 0)
		{
			combinedTallies = history.LifetimeTallies;
			return combinedTallies;
		}
		combinedTallies = MapTally.Copy(history.LifetimeTallies);
		MapTally.AddAll(combinedTallies, session.Tallies);
		return combinedTallies;
	}

	private void DrawListSwitch()
	{
		SettingsControls.Translate(ListNames, listLabels);
		int selected = (int)listView;
		ImGui.SetNextItemWidth(GlassworkSizes.SegmentedWidth(listLabels));
		ImGui.PushID("atm_hist_list");
		bool flag = Gw.Segmented(ref selected, listLabels);
		ImGui.PopID();
		if (flag)
		{
			listView = (ListView)selected;
		}
	}

	private static void Label(string text)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 vector = TextDraw.SectionTitleSize(text);
		TextDraw.SectionTitle(text, cursorScreenPos, Styling.TextStrong);
		ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, vector.Y + 8f * globalScale));
	}

	private static int LoggedPortals(MapLog mapLog, WorkLog workLog)
	{
		int num = 0;
		foreach (MapLogEntry entry in mapLog.Entries)
		{
			if (entry.Portal)
			{
				num++;
			}
		}
		foreach (WorkLogEntry entry2 in workLog.Entries)
		{
			if (entry2.Portal)
			{
				num++;
			}
		}
		return num;
	}

	private void DrawLifetime(RunHistory.LifetimeTotals totals, long lootValue, int portals)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 8f * globalScale;
		float width = (ImGui.GetContentRegionAvail().X - num * 4f) / 5f;
		bool enabled = LootPrices.Enabled;
		long num2 = totals.GilLooted + (enabled ? lootValue : 0);
		string detail = ((totals.Runs > 0) ? runsText.Get(totals.Runs, (long key) => Loc.Plural(L.History.TileRunsCount, (int)key)) : null);
		string detail2 = ((totals.MapsRun > 0 && totals.GilSpent > 0) ? perMapText.Get(totals.GilSpent / totals.MapsRun, (long key) => Loc.T(L.History.TilePerMap, key.ToString("N0", Loc.Culture))) : null);
		string value = mapsText.Get(totals.Maps, (long key) => key.ToString("N0", Loc.Culture));
		string value2 = costText.Get(totals.GilSpent, (long key) => key.ToString("N0", Loc.Culture));
		string value3 = revenueText.Get(num2, (long key) => key.ToString("N0", Loc.Culture));
		string detail3 = netText.Get(num2 - totals.GilSpent, (long key) => Loc.T(L.History.TileNet, key.ToString("+#,0;-#,0;0", Loc.Culture)));
		string value4 = portalsText.Get(portals, (long key) => key.ToString("N0", Loc.Culture));
		string value5 = tomestonesText.Get(totals.Tomestones, (long key) => key.ToString("N0", Loc.Culture));
		MetricTile.Draw(Loc.T(L.History.TileMaps), value, detail, Styling.AccentBlue, width);
		ImGui.SameLine(0f, num);
		MetricTile.Draw(Loc.T(L.History.TileCost), value2, detail2, Styling.AccentRose, width);
		ImGui.SameLine(0f, num);
		MetricTile.Draw(Loc.T(L.History.TileRevenue), value3, detail3, Styling.AccentAmber, width);
		if (ImGui.IsItemHovered())
		{
			string text = Loc.T(L.Run.TooltipCount, Loc.T(L.Market.TooltipLooted), totals.GilLooted.ToString("N0", Loc.Culture));
			string text2 = (enabled ? Loc.T(L.Run.TooltipCount, Loc.T(L.Stats.LootValue), lootValue.ToString("N0", Loc.Culture)) : Loc.T(L.Stats.PricesOff));
			Tooltip.Show(text + "\n" + text2);
		}
		ImGui.SameLine(0f, num);
		MetricTile.Draw(Loc.T(L.History.TilePortals), value4, null, Styling.AccentNebula, width);
		ImGui.SameLine(0f, num);
		MetricTile.Draw(Loc.T(L.History.TileTomestones), value5, null, Styling.AccentMint, width);
	}

	private static void DrawEmptyState()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 110f * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		Paint.Surface(ImGui.GetWindowDrawList(), cursorScreenPos, max, 10f * globalScale, Vector4.Zero, Styling.WithAlpha(Styling.BorderDim, 0.5f), topLight: false);
		Vector2 center = new Vector2((cursorScreenPos.X + max.X) * 0.5f, cursorScreenPos.Y + vector.Y * 0.42f);
		ProgressRing.CenterIcon(center, FontAwesomeIcon.History, Styling.TextMuted, 26f * globalScale);
		TextDraw.Center(Loc.T(L.History.NoRuns), center.X, center.Y + 22f * globalScale, Styling.TextMuted);
		ImGui.Dummy(vector);
	}

	private static void DrawChart(RunHistory history)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		List<RunRecord> records = history.Records;
		int num = Math.Min(24, records.Count);
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 96f * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Surface(windowDrawList, cursorScreenPos, max, 10f * globalScale, Vector4.Zero, Styling.WithAlpha(Styling.BorderDim, 0.5f), topLight: false);
		float num2 = 14f * globalScale;
		Vector2 min = new Vector2(cursorScreenPos.X + num2, cursorScreenPos.Y + 28f * globalScale);
		Vector2 max2 = new Vector2(max.X - num2, max.Y - 12f * globalScale);
		float num3 = max2.X - min.X;
		float num4 = max2.Y - min.Y;
		int num5 = 1;
		for (int i = 0; i < num; i++)
		{
			num5 = Math.Max(num5, records[i].MapsCompleted);
		}
		using (Fonts.PushCaption())
		{
			TextDraw.At(Loc.Plural(L.History.ChartRange, num), new Vector2(min.X, cursorScreenPos.Y + 9f * globalScale), Styling.TextMuted);
			TextDraw.Right(Loc.T(L.History.ChartPeak, num5), max2.X, cursorScreenPos.Y + 9f * globalScale, Styling.TextMuted);
		}
		windowDrawList.AddLine(new Vector2(min.X, max2.Y), new Vector2(max2.X, max2.Y), Paint.Col(Styling.WithAlpha(Styling.BorderDim, 0.7f)), 1f);
		float num6 = 2f * globalScale;
		float num7 = MathF.Max(2f * globalScale, (num3 - num6 * (float)(num - 1)) / (float)num);
		float num8 = num7 + num6;
		int num9 = -1;
		if (Hit.HoveringRect(min, max2))
		{
			num9 = (int)((ImGui.GetMousePos().X - min.X) / num8);
			if (num9 >= num)
			{
				num9 = -1;
			}
		}
		float rounding = MathF.Min(4f * globalScale, num7 * 0.5f);
		for (int j = 0; j < num; j++)
		{
			RunRecord runRecord = records[num - 1 - j];
			float num10 = MathF.Max(2f * globalScale, num4 * (float)runRecord.MapsCompleted / (float)num5);
			Vector2 pMin = new Vector2(min.X + num8 * (float)j, max2.Y - num10);
			Vector2 pMax = new Vector2(pMin.X + num7, max2.Y);
			Vector4 color = ((j == num9) ? Styling.AccentGlowSoft : Styling.AccentGlow);
			windowDrawList.AddRectFilled(pMin, pMax, Paint.Col(color), rounding, ImDrawFlags.RoundCornersTop);
		}
		if (num9 >= 0)
		{
			Tooltip.Show(ChartTooltip(records[num - 1 - num9]));
		}
		ImGui.Dummy(vector);
	}

	private static string ChartTooltip(RunRecord record)
	{
		return Loc.T(L.History.ChartTooltip, RelativeTime(record.EndedAtUtc), record.MapsCompleted, Formatting.Elapsed(record.Duration));
	}

	private static void DrawRow(RunRecord record, int index)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 60f * globalScale);
		if (!ImGui.IsRectVisible(vector))
		{
			ImGui.Dummy(vector);
			return;
		}
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		ImGui.PushID(index + 1);
		Hit.Result result = Hit.Area("##run", vector, enabled: true, handCursor: false);
		float hover = Motion.Hover(Motion.Key("##run"), result.Hovered);
		ImGui.PopID();
		Paint.Tile(windowDrawList, cursorScreenPos, max, 10f * globalScale, Styling.AccentGlow, 0.02f, hover);
		float num = 14f * globalScale;
		float num2 = cursorScreenPos.Y + vector.Y * 0.5f;
		float num3 = DrawRunIcon(cursorScreenPos.X + num, num2);
		string text = RelativeTime(record.EndedAtUtc);
		string arg = (string.IsNullOrEmpty(record.JobAbbreviation) ? "-" : GameGlyphs.Cover(record.JobAbbreviation));
		string text2 = Loc.T(L.History.RowDetail, arg, Formatting.Elapsed(record.Duration));
		Vector2 vector2 = TextDraw.Measure(text);
		Vector2 vector3;
		using (Fonts.PushCaption())
		{
			vector3 = TextDraw.Measure(text2);
		}
		float num4 = num2 - (vector2.Y + 3f * globalScale + vector3.Y) * 0.5f;
		TextDraw.At(text, new Vector2(num3, num4), Styling.TextStrong);
		RunEnd? endedBy = record.EndedBy;
		if (endedBy.HasValue)
		{
			RunEnd valueOrDefault = endedBy.GetValueOrDefault();
			Badge.DrawLeft(windowDrawList, Loc.T(RunEnds.Label(valueOrDefault)), EndColor(valueOrDefault), num3 + vector2.X + 12f * globalScale, num4 + vector2.Y * 0.5f);
		}
		using (Fonts.PushCaption())
		{
			TextDraw.At(text2, new Vector2(num3, num4 + vector2.Y + 3f * globalScale), Styling.TextDim);
		}
		float num5 = 64f * globalScale;
		float num6 = max.X - num - num5;
		DrawMetric(num6, num2, num5, NumberText.Of(record.MapsCompleted), Loc.T(L.History.TileMaps), Styling.AccentBlue);
		float x = num6 - num5;
		int netGil = record.NetGil;
		DrawMetric(x, num2, num5, (netGil != 0) ? netGil.ToString("N0", Loc.Culture) : "-", Loc.T(L.History.TileGil), GilColor(netGil));
		if (result.Hovered)
		{
			DrawRunTooltip(record);
		}
	}

	private static Vector4 GilColor(long netGil)
	{
		if (netGil <= 0)
		{
			if (netGil < 0)
			{
				return Styling.AccentRose;
			}
			return Styling.TextMuted;
		}
		return Styling.AccentAmber;
	}

	private static Vector4 EndColor(RunEnd ending)
	{
		switch (ending)
		{
		case RunEnd.OutOfMaps:
		case RunEnd.MapLimit:
		case RunEnd.TimeLimit:
		case RunEnd.SingleMap:
		case RunEnd.Dungeon:
		case RunEnd.StopAfterMap:
			return Styling.AccentMint;
		case RunEnd.Stopped:
			return Styling.TextDim;
		case RunEnd.Faulted:
			return Styling.AccentRose;
		default:
			return Styling.AccentAmber;
		}
	}

	private static float DrawRunIcon(float x, float midY)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 18f * globalScale;
		Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.Map);
		TextDraw.Icon(FontAwesomeIcon.Map, new Vector2(x + (num - vector.X) * 0.5f, midY - vector.Y * 0.5f), Styling.TextDim);
		return x + num + 10f * globalScale;
	}

	private static void DrawMetric(float x, float midY, float width, string value, string label, Vector4 color)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = TextDraw.Measure(value);
		Vector2 vector2 = TextDraw.SmallCapsSize(label);
		float num = midY - (vector.Y + 2f * globalScale + vector2.Y) * 0.5f;
		float num2 = x + width * 0.5f;
		TextDraw.At(value, new Vector2(num2 - vector.X * 0.5f, num), color);
		TextDraw.SmallCaps(label, new Vector2(num2 - vector2.X * 0.5f, num + vector.Y + 2f * globalScale), Styling.TextMuted);
	}

	private static void DrawRunTooltip(RunRecord record)
	{
		using (Tooltip.Begin())
		{
			Tooltip.Text(record.EndedAtUtc.ToLocalTime().ToString("g", Loc.Culture), Styling.TextStrong);
			if (record.MapsPerHour > 0.0)
			{
				Tooltip.Text(Loc.T(L.History.TooltipRate, record.MapsPerHour.ToString("F1", Loc.Culture)));
			}
			Tooltip.Text(Loc.T(L.Run.TooltipMapsRun, record.MapsRun));
			CountLine(Loc.T(MapOutcomes.Label(MapOutcome.TimedOut)), record.MapsTimedOut);
			CountLine(Loc.T(MapOutcomes.Label(MapOutcome.Died)), record.MapsKnockedOut);
			CountLine(Loc.T(MapOutcomes.Label(MapOutcome.DigFailed)), record.MapsDigFailed);
			CountLine(Loc.T(MapOutcomes.Label(MapOutcome.Unreachable)), record.MapsUnreachable);
			CountLine(Loc.T(MapOutcomes.Label(MapOutcome.Faulted)), record.MapsFaulted);
			CountLine(Loc.T(L.History.MapsGathered), record.MapsGathered);
			CountLine(Loc.T(L.History.TilePortals), record.PortalsSeen);
			CountLine(Loc.T(L.History.Items), record.ItemsGained);
			CountLine(Loc.T(L.History.TileTomestones), record.Tomestones);
			long num = LootPrices.ValueOf(record.Tallies);
			int value;
			if (record.MapsBought > 0 || num > 0)
			{
				LocString tooltipCount = L.Run.TooltipCount;
				string arg = Loc.T(L.Market.TooltipLooted);
				value = record.Gil;
				Tooltip.Text(Loc.T(tooltipCount, arg, value.ToString("N0", Loc.Culture)));
			}
			if (num > 0)
			{
				Tooltip.Text(Loc.T(L.Run.TooltipCount, Loc.T(L.Stats.LootValue), num.ToString("N0", Loc.Culture)));
			}
			if (record.MapsBought > 0)
			{
				LocString tooltipCount2 = L.Run.TooltipCount;
				string arg2 = Loc.T(L.Market.TooltipSpent);
				value = record.GilSpentOnMaps;
				Tooltip.Text(Loc.T(tooltipCount2, arg2, value.ToString("N0", Loc.Culture)));
				CountLine(Loc.T(L.Market.TooltipBought), record.MapsBought);
			}
			Dictionary<uint, int> notableItems = record.NotableItems;
			if (notableItems != null && notableItems.Count > 0)
			{
				Tooltip.Text(Loc.T(L.Run.TooltipNotable));
				foreach (KeyValuePair<uint, int> item in notableItems)
				{
					item.Deconstruct(out var key, out value);
					uint itemId = key;
					int arg3 = value;
					Tooltip.Text(Loc.T(L.Run.TooltipItem, NotableLoot.Name(itemId), arg3), Styling.AccentAmberSoft);
				}
			}
			RunEnd? endedBy = record.EndedBy;
			if (endedBy.HasValue)
			{
				RunEnd valueOrDefault = endedBy.GetValueOrDefault();
				Tooltip.Text(Loc.T(L.Run.TooltipCount, Loc.T(L.History.EndedBy), Loc.T(RunEnds.Label(valueOrDefault))));
			}
			if (record.Refusal != MapRefusal.None)
			{
				Tooltip.Text(Loc.T(MapOutcomes.Reason(record.Refusal)), Styling.AccentAmberSoft);
			}
		}
	}

	private static void CountLine(string label, int count)
	{
		if (count > 0)
		{
			Tooltip.Text(Loc.T(L.Run.TooltipCount, label, count));
		}
	}

	private static string RelativeTime(DateTime utc)
	{
		TimeSpan timeSpan = DateTime.UtcNow - utc;
		if (timeSpan.TotalSeconds < 60.0)
		{
			return Loc.T(L.History.JustNow);
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return Loc.T(L.History.MinutesAgo, (int)timeSpan.TotalMinutes);
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return Loc.T(L.History.HoursAgo, (int)timeSpan.TotalHours);
		}
		if (!(timeSpan.TotalDays < 7.0))
		{
			return utc.ToLocalTime().ToString("M", Loc.Culture);
		}
		return Loc.T(L.History.DaysAgo, (int)timeSpan.TotalDays);
	}

	private void DrawClearControl(RunHistory history, MapLog mapLog, WorkLog workLog)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float x = ImGui.GetContentRegionAvail().X;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float num = Motion.Transition(Motion.Key("##atm_hist_clear_state"), confirmClear);
		float num2 = (1f - num) * 12f * globalScale;
		using (Motion.PushAlpha(num))
		{
			if (!confirmClear)
			{
				string label = Loc.T(L.History.ClearHistory);
				ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + x - PillButton.Width(label, FontAwesomeIcon.Trash) - num2, cursorScreenPos.Y));
				if (PillButton.Draw("##atm_hist_clear", label, Styling.AccentRose, PillButton.Emphasis.Ghost, FontAwesomeIcon.Trash))
				{
					confirmClear = true;
				}
				return;
			}
			string text = Loc.T(L.History.ClearQuestion);
			string label2 = Loc.T(L.History.ClearYes);
			string label3 = Loc.T(L.Common.Cancel);
			Vector2 vector = TextDraw.Measure(text);
			float num3 = PillButton.Width(label2);
			float num4 = PillButton.Width(label3);
			float num5 = 8f * globalScale;
			float num6 = 28f * globalScale;
			float num7 = cursorScreenPos.X + x - num4 - num2;
			ImGui.SetCursorScreenPos(new Vector2(num7, cursorScreenPos.Y));
			if (PillButton.Draw("##atm_hist_clear_no", label3, Styling.AccentGlow, PillButton.Emphasis.Ghost))
			{
				confirmClear = false;
			}
			num7 -= num5 + num3;
			ImGui.SetCursorScreenPos(new Vector2(num7, cursorScreenPos.Y));
			if (PillButton.Draw("##atm_hist_clear_yes", label2, Styling.AccentRose, PillButton.Emphasis.Filled))
			{
				history.Clear();
				mapLog.Clear();
				workLog.Clear();
				confirmClear = false;
			}
			TextDraw.At(text, new Vector2(num7 - num5 * 1.5f - vector.X, cursorScreenPos.Y + (num6 - vector.Y) * 0.5f), Styling.AccentRoseSoft);
		}
	}
}
