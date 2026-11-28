using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using ShiroAutoTreasureMaps.Core;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace ShiroAutoTreasureMaps.Windows.Pages;

internal sealed class LogPage
{
	private readonly record struct Columns(float Time, float Tag, float Source, float MessageX);

	private struct RowText
	{
		public long Sequence;

		public int Repeat;

		public float MessageWidth;

		public float FontSize;

		public string Time;

		public string Message;

		public string? RepeatLabel;
	}

	private const float ToolbarGap = 8f;

	private const float SectionGap = 10f;

	private const float MinimumListHeight = 120f;

	private const int NoticeMs = 1800;

	private const int ClearConfirmMs = 3000;

	private static readonly RunLogLevel[] chipLevels = new RunLogLevel[5]
	{
		RunLogLevel.Verbose,
		RunLogLevel.Debug,
		RunLogLevel.Info,
		RunLogLevel.Warning,
		RunLogLevel.Error
	};

	private static readonly LocString[] chipLabels = new LocString[5]
	{
		L.Log.LevelVerbose,
		L.Log.LevelDebug,
		L.Log.LevelInfo,
		L.Log.LevelWarning,
		L.Log.LevelError
	};

	private static readonly string[] chipIds = new string[5] { "##atm_log_verbose", "##atm_log_debug", "##atm_log_info", "##atm_log_warning", "##atm_log_error" };

	private readonly RunLogLine[] view = new RunLogLine[3000];

	private readonly int[] levelTotals = new int[5];

	private int viewCount;

	private int bufferedCount;

	private int builtVersion = -1;

	private RunLogFilter builtFilter;

	private int levelMask = 31;

	private string search = string.Empty;

	private string? source;

	private bool searchFocused;

	private bool focusSearch;

	private long copiedAtMs;

	private long clearArmedAtMs;

	private string? notice;

	private long noticeAtMs;

	private const float InspectorShare = 0.34f;

	private const float InspectorMinHeight = 120f;

	private const float InspectorMaxHeight = 300f;

	private const float CardPadX = 14f;

	private const float CardPadY = 10f;

	private const float HeaderGap = 8f;

	private const float StatusGap = 8f;

	private const float InspectorIconButton = 26f;

	private const float InspectorWrapSlack = 6f;

	private const string StampFormat = "yyyy-MM-dd HH:mm:ss.fff";

	private const string InspectorDetailId = "##atm_log_detail";

	private const string DetailSeparator = "\n\n";

	private long inspectedSequence;

	private int inspectedRepeat;

	private float inspectedWidth;

	private float inspectedFontSize;

	private string inspectedStamp = string.Empty;

	private string inspectedText = string.Empty;

	private const int RowCacheSize = 256;

	private const float ListPadX = 6f;

	private const float ListPadY = 6f;

	private const float RowPadX = 10f;

	private const float RowPadY = 4f;

	private const float ColumnGap = 12f;

	private const float TagPadX = 6f;

	private const float MaxSourceColumn = 150f;

	private const float SelectionBarWidth = 2.5f;

	private const float TrailingGap = 8f;

	private const float JumpInset = 12f;

	private const string ListId = "##atm_log_list";

	private const string MenuId = "##atm_log_menu";

	private const string TimeSample = "00:00:00.000";

	private const string MultilineMark = " …";

	private static readonly string[] tagLabels = new string[5] { "VERB", "DBUG", "INFO", "WARN", "ERR" };

	private readonly RowText[] rowCache = new RowText[256];

	private readonly Dictionary<string, float> sourceWidths = new Dictionary<string, float>(StringComparer.Ordinal);

	private bool follow = true;

	private float lastScrollMax;

	private long detachedTail;

	private int newWhileDetached;

	private int pendingScrollIndex = -1;

	private int contextIndex = -1;

	private float sourceColumn;

	private float measuredFontSize;

	private long anchorSequence;

	private long focusSequence;

	private RunLogFilter Filter => new RunLogFilter(levelMask, search, source);

	private bool HasSelection => anchorSequence != 0;

	public void Draw()
	{
		RunLog.MarkSeen();
		Refresh();
		PageHeader.Draw(Loc.T(L.Log.Title), Loc.Plural(L.Log.Entries, bufferedCount));
		DrawToolbar();
		Styling.VSpace(8f);
		DrawFilters();
		Styling.VSpace(10f);
		float globalScale = ImGuiHelpers.GlobalScale;
		float y = ImGui.GetStyle().ItemSpacing.Y;
		float num = InspectorHeight();
		float num2 = ((num > 0f) ? (10f * globalScale + y + num + y) : 0f);
		float num3 = y + num2 + 8f * globalScale + y + StatusLineHeight();
		float height = MathF.Max(120f * globalScale, ImGui.GetContentRegionAvail().Y - num3);
		DrawList(height);
		DrawInspector(num);
		DrawStatus();
		HandleShortcuts();
	}

	private void Refresh()
	{
		RunLogFilter filter = Filter;
		int version = RunLog.Version;
		if (version != builtVersion || !(filter == builtFilter))
		{
			long previousTail = ((viewCount > 0) ? view[viewCount - 1].Sequence : 0);
			viewCount = RunLog.Snapshot(in filter, view, levelTotals);
			bufferedCount = 0;
			for (int i = 0; i < 5; i++)
			{
				bufferedCount += levelTotals[i];
			}
			OnViewRebuilt(previousTail, filter != builtFilter);
			builtVersion = version;
			builtFilter = filter;
		}
	}

	private void DrawToolbar()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float y = 30f * globalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = 8f * globalScale;
		long tickCount = Environment.TickCount64;
		string label;
		if (tickCount - copiedAtMs < 1800)
		{
			label = Loc.T(L.Log.Copied);
		}
		else
		{
			label = (builtFilter.IsNarrowed ? Loc.Plural(L.Log.CopyFiltered, viewCount) : Loc.T(L.Log.CopyAll));
		}
		bool flag = tickCount - clearArmedAtMs < 3000;
		string label2 = Loc.T(flag ? L.Log.ConfirmClear : L.Log.Clear);
		float num2 = PillButton.Width(label, FontAwesomeIcon.Copy);
		float num3 = PillButton.Width(label2, FontAwesomeIcon.Eraser);
		float num4 = MathF.Max(1f, x - num2 - num3 - num * 2f);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		if (SearchField.Draw("##atm_log_search", Loc.T(L.Log.SearchHint), ref search, ref searchFocused, num4, 30f, focusSearch))
		{
			ClearSelection();
		}
		focusSearch = false;
		ImGui.SetCursorScreenPos(cursorScreenPos + new Vector2(num4 + num, 0f));
		if (PillButton.Draw("##atm_log_copy", label, Styling.AccentGlow, PillButton.Emphasis.Filled, FontAwesomeIcon.Copy, viewCount > 0, 30f, Loc.T(L.Log.CopyTooltip)))
		{
			CopyView();
		}
		ImGui.SetCursorScreenPos(cursorScreenPos + new Vector2(num4 + num2 + num * 2f, 0f));
		if (PillButton.Draw("##atm_log_clear", label2, flag ? Styling.AccentRose : Styling.TextSecondary, flag ? PillButton.Emphasis.Tinted : PillButton.Emphasis.Ghost, FontAwesomeIcon.Eraser, bufferedCount > 0, 30f))
		{
			if (flag)
			{
				RunLog.Clear();
				ClearSelection();
				clearArmedAtMs = 0L;
			}
			else
			{
				clearArmedAtMs = tickCount;
			}
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, y));
	}

	private void DrawFilters()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 28f * globalScale;
		float num2 = 8f * globalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float x2 = cursorScreenPos.X;
		float y = cursorScreenPos.Y;
		for (int i = 0; i < chipLevels.Length; i++)
		{
			RunLogLevel runLogLevel = chipLevels[i];
			string label = Loc.T(chipLabels[i]);
			string count = levelTotals[(uint)runLogLevel].ToString(Loc.Culture);
			float num3 = FilterChip.Width(label, count);
			WrapIfNeeded(ref x2, ref y, num3, cursorScreenPos.X, x, num, num2);
			ImGui.SetCursorScreenPos(new Vector2(x2, y));
			string id = chipIds[i];
			Vector4 accent = LevelColor(runLogLevel);
			bool active = builtFilter.Shows(runLogLevel);
			string tooltip = Loc.T(L.Log.LevelTooltip);
			if (FilterChip.Draw(id, label, count, accent, active, 28f, null, tooltip))
			{
				ToggleLevel(runLogLevel, ImGui.GetIO().KeyShift);
			}
			x2 += num3 + num2;
		}
		if (source != null)
		{
			string label2 = Loc.T(L.Log.SourceChip, source);
			float itemWidth = FilterChip.Width(label2, null, FontAwesomeIcon.Times);
			WrapIfNeeded(ref x2, ref y, itemWidth, cursorScreenPos.X, x, num, num2);
			ImGui.SetCursorScreenPos(new Vector2(x2, y));
			if (FilterChip.Draw("##atm_log_source", label2, null, Styling.AccentNebula, active: true, 28f, FontAwesomeIcon.Times, Loc.T(L.Log.SourceChipTooltip)))
			{
				source = null;
				ClearSelection();
			}
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, y - cursorScreenPos.Y + num));
	}

	private static void WrapIfNeeded(ref float x, ref float y, float itemWidth, float left, float width, float height, float gap)
	{
		if (!(x <= left) && !(x + itemWidth <= left + width))
		{
			x = left;
			y += height + gap;
		}
	}

	private void ToggleLevel(RunLogLevel level, bool solo)
	{
		int num = 1 << (int)level;
		if (solo)
		{
			levelMask = ((levelMask == num) ? 31 : num);
		}
		else
		{
			levelMask ^= num;
		}
		ClearSelection();
	}

	private void ResetFilters()
	{
		levelMask = 31;
		search = string.Empty;
		source = null;
		ClearSelection();
	}

	private void ShowNotice(string text)
	{
		notice = text;
		noticeAtMs = Environment.TickCount64;
	}

	private static Vector4 LevelColor(RunLogLevel level)
	{
		return level switch
		{
			RunLogLevel.Verbose => Styling.TextDim, 
			RunLogLevel.Debug => Styling.AccentBlue, 
			RunLogLevel.Warning => Styling.AccentAmber, 
			RunLogLevel.Error => Styling.AccentRose, 
			_ => Styling.AccentGlow, 
		};
	}

	private static Vector4 MessageColor(RunLogLevel level)
	{
		return level switch
		{
			RunLogLevel.Verbose => Styling.TextMuted, 
			RunLogLevel.Debug => Styling.TextDim, 
			RunLogLevel.Warning => Styling.AccentAmberSoft, 
			RunLogLevel.Error => Styling.AccentRoseSoft, 
			_ => Styling.TextSecondary, 
		};
	}

	private float InspectorHeight()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		if (!HasSelection)
		{
			return 0f;
		}
		if (SingleSelectionIndex() < 0)
		{
			return 50f * globalScale;
		}
		return Math.Clamp(ImGui.GetContentRegionAvail().Y * 0.34f, 120f * globalScale, 300f * globalScale);
	}

	private void DrawInspector(float height)
	{
		if (HasSelection)
		{
			Styling.VSpace(10f);
			int num = SingleSelectionIndex();
			if (num < 0)
			{
				DrawSelectionBar();
			}
			else
			{
				DrawLineCard(num, height);
			}
		}
	}

	private void DrawSelectionBar()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = 50f * globalScale;
		Paint.Surface(ImGui.GetWindowDrawList(), cursorScreenPos, cursorScreenPos + new Vector2(x, num), 10f * globalScale, Styling.WithAlpha(Styling.AccentGlow, 0.08f), Styling.WithAlpha(Styling.AccentGlow, 0.35f));
		(int Low, int High) tuple = SelectionIndices();
		int item = tuple.Low;
		int item2 = tuple.High;
		string text = Loc.Plural(L.Log.Selected, item2 - item + 1);
		Vector2 vector = TextDraw.Measure(text);
		TextDraw.At(text, new Vector2(cursorScreenPos.X + 14f * globalScale, cursorScreenPos.Y + (num - vector.Y) * 0.5f), Styling.TextStrong);
		string label = Loc.T(L.Log.ClearSelection);
		string label2 = Loc.T(L.Log.CopySelection);
		float num2 = PillButton.Width(label, FontAwesomeIcon.Times);
		float num3 = PillButton.Width(label2, FontAwesomeIcon.Copy);
		float num4 = cursorScreenPos.X + x - 14f * globalScale;
		float y = cursorScreenPos.Y + 10f * globalScale;
		ImGui.SetCursorScreenPos(new Vector2(num4 - num2, y));
		if (PillButton.Draw("##atm_log_sel_clear", label, Styling.TextSecondary, PillButton.Emphasis.Ghost, FontAwesomeIcon.Times, enabled: true, 30f))
		{
			ClearSelection();
		}
		ImGui.SetCursorScreenPos(new Vector2(num4 - num2 - 8f * globalScale - num3, y));
		if (PillButton.Draw("##atm_log_sel_copy", label2, Styling.AccentGlow, PillButton.Emphasis.Tinted, FontAwesomeIcon.Copy, enabled: true, 30f))
		{
			CopyRange(item, item2);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, num));
	}

	private void DrawLineCard(int index, float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		RunLogLine line = view[index];
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		if (inspectedSequence != line.Sequence || inspectedRepeat != line.Repeat)
		{
			inspectedStamp = line.AtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
		}
		Vector4 vector = LevelColor(line.Level);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Paint.Surface(windowDrawList, cursorScreenPos, cursorScreenPos + new Vector2(x, height), 10f * globalScale, Vector4.Zero, Styling.WithAlpha(vector, 0.45f));
		Paint.Fill(windowDrawList, cursorScreenPos, new Vector2(cursorScreenPos.X + 2.5f * globalScale, cursorScreenPos.Y + height), vector, 10f * globalScale, ImDrawFlags.RoundCornersLeft);
		float num = 14f * globalScale;
		float num2 = 10f * globalScale;
		float num3 = 26f * globalScale;
		float num4 = MathF.Max(num3, TextDraw.LineHeight());
		float num5 = cursorScreenPos.X + num;
		float num6 = cursorScreenPos.Y + num2 + num4 * 0.5f;
		using (Fonts.PushCaption())
		{
			Vector2 size = new Vector2(TextDraw.Measure(tagLabels[3]).X + 12f * globalScale, TextDraw.LineHeight() + 4f * globalScale);
			DrawTag(windowDrawList, line.Level, new Vector2(num5, num6 - size.Y * 0.5f), size);
			num5 += size.X + 8f * globalScale;
			string text;
			if (line.Repeat <= 1)
			{
				text = inspectedStamp + " · " + line.Source;
			}
			else
			{
				InlineArray5<string> buffer = default;
				buffer[0] = inspectedStamp;
				buffer[1] = " · ";
				buffer[2] = line.Source;
				buffer[3] = " · ";
				buffer[4] = Loc.T(L.Log.Repeated, line.Repeat);
				text = string.Concat((ReadOnlySpan<string?>)buffer);
			}
			float maxWidth = MathF.Max(1f, cursorScreenPos.X + x - num - num3 * 2f - 8f * globalScale - num5);
			TextDraw.At(TextDraw.Truncate(text, maxWidth), new Vector2(num5, num6 - TextDraw.LineHeight() * 0.5f), Styling.TextDim);
		}
		float num7 = cursorScreenPos.X + x - num - num3;
		ImGui.SetCursorScreenPos(new Vector2(num7, num6 - num3 * 0.5f));
		if (IconButton.Draw(FontAwesomeIcon.Times, "##atm_log_inspect_close", num3, Styling.TextDim, Loc.T(L.Log.Close)))
		{
			ClearSelection();
		}
		ImGui.SetCursorScreenPos(new Vector2(num7 - num3 - 8f * globalScale * 0.5f, num6 - num3 * 0.5f));
		if (IconButton.Draw(FontAwesomeIcon.Copy, "##atm_log_inspect_copy", num3, Styling.AccentGlowSoft, Loc.T(L.Log.CopyLine)))
		{
			CopyRange(index, index);
		}
		float num8 = cursorScreenPos.Y + num2 + num4 + 8f * globalScale;
		Vector2 size2 = new Vector2(x - num * 2f, cursorScreenPos.Y + height - num2 - num8);
		if (size2.Y > 1f)
		{
			ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + num, num8));
			DrawInspectedBody(in line, size2);
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, height));
	}

	private void DrawInspectedBody(in RunLogLine line, Vector2 size)
	{
		using (Fonts.PushCaption())
		{
			RefreshInspected(in line, size.X - ImGui.GetStyle().ScrollbarSize - 6f * ImGuiHelpers.GlobalScale);
			using (ImRaii.PushColor(ImGuiCol.FrameBg, Vector4.Zero).Push(ImGuiCol.Text, (line.Detail == null) ? MessageColor(line.Level) : Styling.TextSecondary))
			{
				using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero))
				{
					ImGui.InputTextMultiline("##atm_log_detail", ref inspectedText, inspectedText.Length + 1, size, ImGuiInputTextFlags.ReadOnly);
				}
			}
		}
	}

	private void RefreshInspected(in RunLogLine line, float wrapWidth)
	{
		float fontSize = ImGui.GetFontSize();
		if (inspectedSequence != line.Sequence || inspectedRepeat != line.Repeat || inspectedWidth != wrapWidth || inspectedFontSize != fontSize)
		{
			inspectedSequence = line.Sequence;
			inspectedRepeat = line.Repeat;
			inspectedWidth = wrapWidth;
			inspectedFontSize = fontSize;
			string text = ((line.Detail == null) ? line.Message : (line.Message + "\n\n" + line.Detail));
			inspectedText = TextWrap.Hard(text, wrapWidth);
		}
	}

	private static float StatusLineHeight()
	{
		using (Fonts.PushCaption())
		{
			return TextDraw.LineHeight();
		}
	}

	private void DrawStatus()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Styling.VSpace(8f);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		long tickCount = Environment.TickCount64;
		float num = cursorScreenPos.X + x;
		float num2;
		using (Fonts.PushCaption())
		{
			num2 = TextDraw.LineHeight();
			float num4;
			if (notice != null && tickCount - noticeAtMs < 1800)
			{
				Vector2 vector = TextDraw.IconSize(FontAwesomeIcon.Check);
				TextDraw.Icon(FontAwesomeIcon.Check, new Vector2(cursorScreenPos.X, cursorScreenPos.Y + (num2 - vector.Y) * 0.5f), Styling.AccentMint);
				float num3 = cursorScreenPos.X + vector.X + 8f * globalScale;
				TextDraw.At(notice, new Vector2(num3, cursorScreenPos.Y), Styling.AccentMintSoft);
				num4 = num3 + TextDraw.Measure(notice).X;
			}
			else
			{
				num4 = DrawShowing(cursorScreenPos);
			}
			string text = Loc.T(L.Log.Shortcuts);
			float x2 = TextDraw.Measure(text).X;
			if (num - x2 > num4 + 12f * globalScale * 2f)
			{
				TextDraw.At(text, new Vector2(num - x2, cursorScreenPos.Y), Styling.TextMuted);
			}
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, num2));
	}

	private float DrawShowing(Vector2 origin)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		string text = Loc.T(L.Log.Showing, viewCount.ToString("N0", Loc.Culture), bufferedCount.ToString("N0", Loc.Culture));
		TextDraw.At(text, origin, Styling.TextDim);
		float num = origin.X + TextDraw.Measure(text).X;
		if (!builtFilter.IsNarrowed)
		{
			return num;
		}
		string text2 = Loc.T(L.Log.ResetFilters);
		Vector2 vector = TextDraw.Measure(text2);
		Vector2 vector2 = new Vector2(num + 12f * globalScale, origin.Y);
		ImGui.SetCursorScreenPos(vector2);
		Hit.Result result = Hit.Area("##atm_log_reset", vector);
		TextDraw.At(color: result.Hovered ? Styling.AccentGlowSoft : Styling.AccentGlow, text: text2, pos: vector2);
		if (result.Hovered)
		{
			Paint.Hairline(ImGui.GetWindowDrawList(), vector2 + new Vector2(0f, vector.Y), vector2 + vector);
		}
		if (result.Clicked)
		{
			ResetFilters();
		}
		return vector2.X + vector.X;
	}

	private void DrawList(float height)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float x = ImGui.GetContentRegionAvail().X;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Paint.Surface(ImGui.GetWindowDrawList(), cursorScreenPos, cursorScreenPos + new Vector2(x, height), 10f * globalScale, Vector4.Zero, Styling.WithAlpha(Styling.BorderDim, 0.5f));
		using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(6f, 6f) * globalScale))
		{
			using ImRaii.ChildDisposable childDisposable = ImRaii.Child("##atm_log_list", new Vector2(x, height), border: false, ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysUseWindowPadding);
			if (!childDisposable)
			{
				return;
			}
			using (Fonts.PushCaption())
			{
				if (viewCount == 0)
				{
					DrawEmpty();
					return;
				}
				UpdateFollow();
				DrawRows();
			}
		}
	}

	private void UpdateFollow()
	{
		float scrollY = ImGui.GetScrollY();
		float scrollMaxY = ImGui.GetScrollMaxY();
		float mouseWheel = ImGui.GetIO().MouseWheel;
		if (follow)
		{
			bool num = ImGui.IsWindowHovered() && mouseWheel > 0f;
			bool flag = scrollMaxY <= lastScrollMax + 0.5f && scrollY < scrollMaxY - 2f;
			if (num | flag)
			{
				Detach();
			}
		}
		else if (scrollY >= scrollMaxY - 2f && mouseWheel <= 0f && pendingScrollIndex < 0)
		{
			follow = true;
		}
	}

	private void Detach()
	{
		follow = false;
		detachedTail = ((viewCount > 0) ? view[viewCount - 1].Sequence : 0);
		newWhileDetached = 0;
	}

	private void DrawRows()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = TextDraw.LineHeight() + 8f * globalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float scrollY = ImGui.GetScrollY();
		float windowHeight = ImGui.GetWindowHeight();
		int num2 = Math.Clamp((int)(scrollY / num) - 1, 0, viewCount);
		int num3 = Math.Min(viewCount, num2 + (int)(windowHeight / num) + 3);
		if (measuredFontSize != ImGui.GetFontSize())
		{
			measuredFontSize = ImGui.GetFontSize();
			sourceWidths.Clear();
			sourceColumn = 0f;
		}
		for (int i = num2; i < num3; i++)
		{
			sourceColumn = MathF.Max(sourceColumn, SourceWidth(view[i].Source));
		}
		Columns columns = MeasureColumns(globalScale);
		int num4 = HoveredRow(cursorScreenPos, x, num);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		for (int j = num2; j < num3; j++)
		{
			Vector2 rowMin = new Vector2(cursorScreenPos.X, cursorScreenPos.Y + (float)j * num);
			DrawRow(windowDrawList, j, rowMin, new Vector2(x, num), columns, j == num4);
		}
		DrawJumpPill(scrollY, windowHeight, x);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, (float)viewCount * num));
		HandleRowMouse(num4);
		ScrollAfterDraw(num, windowHeight);
		DrawContextMenu();
		lastScrollMax = ImGui.GetScrollMaxY();
	}

	private Columns MeasureColumns(float scale)
	{
		float x = TextDraw.Measure("00:00:00.000").X;
		float num = TextDraw.Measure(tagLabels[3]).X + 12f * scale;
		float num2 = MathF.Min(sourceColumn, 150f * scale);
		float num3 = 12f * scale;
		return new Columns(x, num, num2, 10f * scale + x + num3 + num + num3 + num2 + num3);
	}

	private float SourceWidth(string name)
	{
		if (sourceWidths.TryGetValue(name, out var value))
		{
			return value;
		}
		value = TextDraw.Measure(name).X;
		sourceWidths[name] = value;
		return value;
	}

	private int HoveredRow(Vector2 contentOrigin, float innerWidth, float rowHeight)
	{
		if (!ImGui.IsWindowHovered())
		{
			return -1;
		}
		Vector2 mousePos = ImGui.GetMousePos();
		if (mousePos.X < contentOrigin.X || mousePos.X > contentOrigin.X + innerWidth)
		{
			return -1;
		}
		int num = (int)MathF.Floor((mousePos.Y - contentOrigin.Y) / rowHeight);
		if (num < 0 || num >= viewCount)
		{
			return -1;
		}
		return num;
	}

	private void DrawRow(ImDrawListPtr dl, int index, Vector2 rowMin, Vector2 rowSize, Columns columns, bool hovered)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		RunLogLine line = view[index];
		Vector2 vector = rowMin + rowSize;
		bool flag = IsSelected(line.Sequence);
		float rounding = 5f * globalScale;
		if (flag)
		{
			Paint.Fill(dl, rowMin, vector, Styling.WithAlpha(Styling.AccentGlow, hovered ? 0.22f : 0.16f), rounding);
			Paint.Fill(dl, rowMin, new Vector2(rowMin.X + 2.5f * globalScale, vector.Y), Styling.AccentGlow, rounding);
		}
		else if (hovered)
		{
			Paint.Fill(dl, rowMin, vector, Styling.WithAlpha(Styling.Surface2, 0.6f), rounding);
		}
		else if (line.Level == RunLogLevel.Error)
		{
			Paint.Fill(dl, rowMin, vector, Styling.WithAlpha(Styling.AccentRose, 0.07f), rounding);
		}
		else if (line.Level == RunLogLevel.Warning)
		{
			Paint.Fill(dl, rowMin, vector, Styling.WithAlpha(Styling.AccentAmber, 0.05f), rounding);
		}
		else if ((index & 1) == 1)
		{
			Paint.Fill(dl, rowMin, vector, Styling.WithAlpha(Styling.Surface1, 0.3f), rounding);
		}
		float num = TextDraw.LineHeight();
		float y = rowMin.Y + (rowSize.Y - num) * 0.5f;
		float num2 = 12f * globalScale;
		float num3 = rowMin.X + 10f * globalScale;
		float num4 = TrailingWidth(in line, globalScale);
		float messageWidth = MathF.Max(1f, vector.X - 10f * globalScale - num4 - (rowMin.X + columns.MessageX));
		ref RowText reference = ref RowTextFor(in line, messageWidth);
		TextDraw.At(reference.Time, new Vector2(num3, y), Styling.TextMuted);
		num3 += columns.Time + num2;
		DrawTag(dl, line.Level, new Vector2(num3, rowMin.Y + 4f * globalScale * 0.5f), new Vector2(columns.Tag, rowSize.Y - 4f * globalScale));
		num3 += columns.Tag + num2;
		dl.PushClipRect(new Vector2(num3, rowMin.Y), new Vector2(num3 + columns.Source, vector.Y), intersectWithCurrentClipRect: true);
		TextDraw.At(line.Source, new Vector2(num3, y), Styling.TextDim);
		dl.PopClipRect();
		TextDraw.At(reference.Message, new Vector2(rowMin.X + columns.MessageX, y), MessageColor(line.Level));
		DrawTrailing(dl, in line, reference.RepeatLabel, vector, rowSize.Y, hovered);
	}

	private static void DrawTag(ImDrawListPtr dl, RunLogLevel level, Vector2 min, Vector2 size)
	{
		Vector4 c = LevelColor(level);
		Paint.Fill(dl, min, min + size, Styling.WithAlpha(c, 0.14f), size.Y * 0.5f);
		TextDraw.Middle(tagLabels[(uint)level], min, min + size, Styling.Emphasize(c, 0.15f));
	}

	private float TrailingWidth(in RunLogLine line, float scale)
	{
		float num = 0f;
		if (line.Repeat > 1)
		{
			num += RepeatPillWidth(line.Repeat, scale) + 8f * scale;
		}
		if (line.Detail != null)
		{
			num += TextDraw.IconSize(FontAwesomeIcon.AlignLeft).X + 8f * scale;
		}
		return num;
	}

	private static float RepeatPillWidth(int repeat, float scale)
	{
		int num = ((repeat < 10) ? 1 : ((repeat < 100) ? 2 : ((repeat < 1000) ? 3 : 4)));
		return TextDraw.Measure("×").X + TextDraw.Measure("0").X * (float)num + 12f * scale;
	}

	private void DrawTrailing(ImDrawListPtr dl, in RunLogLine line, string? repeatLabel, Vector2 rowMax, float rowHeight, bool hovered)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = rowMax.X - 10f * globalScale;
		float num2 = rowMax.Y - rowHeight * 0.5f;
		if (repeatLabel != null)
		{
			float num3 = RepeatPillWidth(line.Repeat, globalScale);
			Vector2 vector = new Vector2(num - num3, rowMax.Y - rowHeight + 4f * globalScale * 0.5f);
			Vector2 vector2 = new Vector2(num, rowMax.Y - 4f * globalScale * 0.5f);
			Paint.Fill(dl, vector, vector2, Styling.WithAlpha(Styling.Surface3, 0.9f), (vector2.Y - vector.Y) * 0.5f);
			TextDraw.Middle(repeatLabel, vector, vector2, Styling.TextSecondary);
			if (hovered && ImGui.IsMouseHoveringRect(vector, vector2))
			{
				Tooltip.Show(Loc.T(L.Log.Repeated, line.Repeat));
			}
			num = vector.X - 8f * globalScale;
		}
		if (line.Detail != null)
		{
			Vector2 vector3 = TextDraw.IconSize(FontAwesomeIcon.AlignLeft);
			Vector2 vector4 = new Vector2(num - vector3.X, num2 - vector3.Y * 0.5f);
			TextDraw.Icon(FontAwesomeIcon.AlignLeft, vector4, Styling.WithAlpha(LevelColor(line.Level), 0.85f));
			if (hovered && ImGui.IsMouseHoveringRect(vector4, vector4 + vector3))
			{
				Tooltip.Show(Loc.T(L.Log.HasDetails));
			}
		}
	}

	private ref RowText RowTextFor(in RunLogLine line, float messageWidth)
	{
		ref RowText reference = ref rowCache[(int)(line.Sequence & 0xFF)];
		float fontSize = ImGui.GetFontSize();
		if (reference.Sequence == line.Sequence && reference.Repeat == line.Repeat && reference.MessageWidth == messageWidth && reference.FontSize == fontSize)
		{
			return ref reference;
		}
		string text = line.Message;
		int num = text.IndexOfAny(new char[2] { '\r', '\n' });
		if (num >= 0)
		{
			text = string.Concat(text.AsSpan(0, num), " …");
		}
		reference.Sequence = line.Sequence;
		reference.Repeat = line.Repeat;
		reference.MessageWidth = messageWidth;
		reference.FontSize = fontSize;
		reference.Time = RunLog.Time(line.AtUtc);
		reference.Message = TextDraw.Truncate(text, messageWidth);
		reference.RepeatLabel = ((line.Repeat > 1) ? ("×" + line.Repeat.ToString(CultureInfo.InvariantCulture)) : null);
		return ref reference;
	}

	private void DrawJumpPill(float scrollY, float visibleHeight, float innerWidth)
	{
		if (!follow)
		{
			float globalScale = ImGuiHelpers.GlobalScale;
			string label = ((newWhileDetached > 0) ? (Loc.T(L.Log.JumpLatest) + " · " + Loc.Plural(L.Log.NewLines, newWhileDetached)) : Loc.T(L.Log.JumpLatest));
			float num = PillButton.Width(label, FontAwesomeIcon.ArrowDown);
			float num2 = 30f * globalScale;
			float y = ImGui.GetWindowPos().Y;
			float num3 = ImGui.GetCursorScreenPos().X + (innerWidth - num) * 0.5f;
			float num4 = y + visibleHeight - num2 - 12f * globalScale;
			ImGui.SetCursorScreenPos(new Vector2(num3, num4));
			Paint.Shadow(ImGui.GetWindowDrawList(), new Vector2(num3, num4), new Vector2(num3 + num, num4 + num2), num2 * 0.5f, 10f * globalScale, 0.45f);
			if (PillButton.Draw("##atm_log_jump", label, Styling.AccentGlow, PillButton.Emphasis.Filled, FontAwesomeIcon.ArrowDown, enabled: true, 30f))
			{
				follow = true;
				newWhileDetached = 0;
			}
		}
	}

	private void HandleRowMouse(int hoveredIndex)
	{
		if (hoveredIndex < 0 || ImGui.IsAnyItemHovered())
		{
			return;
		}
		if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
		{
			CopyRange(hoveredIndex, hoveredIndex);
			return;
		}
		if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
		{
			ClickRow(hoveredIndex, ImGui.GetIO().KeyShift);
		}
		if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
		{
			if (!IsSelected(view[hoveredIndex].Sequence))
			{
				SelectSingle(hoveredIndex);
			}
			contextIndex = hoveredIndex;
			ImGui.OpenPopup("##atm_log_menu");
		}
	}

	private void ScrollAfterDraw(float rowHeight, float visibleHeight)
	{
		if (pendingScrollIndex >= 0)
		{
			float globalScale = ImGuiHelpers.GlobalScale;
			float num = (float)pendingScrollIndex * rowHeight;
			float scrollY = ImGui.GetScrollY();
			float num2 = visibleHeight - 12f * globalScale;
			if (num < scrollY)
			{
				ImGui.SetScrollY(num);
			}
			else if (num + rowHeight > scrollY + num2)
			{
				ImGui.SetScrollY(num + rowHeight - num2);
			}
			pendingScrollIndex = -1;
		}
		else if (follow)
		{
			ImGui.SetScrollHereY(1f);
		}
	}

	private void DrawContextMenu()
	{
		using ContextMenu.Scope scope = ContextMenu.Begin("##atm_log_menu");
		if (scope.Open && contextIndex >= 0 && contextIndex < viewCount)
		{
			RunLogLine runLogLine = view[contextIndex];
			if (ImGui.MenuItem(Loc.T(L.Log.CopyLine)))
			{
				CopyRange(contextIndex, contextIndex);
			}
			var (num, num2) = SelectionIndices();
			if (num2 > num && ImGui.MenuItem(Loc.T(L.Log.CopySelection) + " (" + Loc.Plural(L.Log.Selected, num2 - num + 1) + ")"))
			{
				CopyRange(num, num2);
			}
			if (ImGui.MenuItem(Loc.T(L.Log.CopyToEnd)))
			{
				CopyRange(contextIndex, viewCount - 1);
			}
			ImGui.Separator();
			if (ImGui.MenuItem(Loc.T(L.Log.OnlySource, runLogLine.Source), selected: false, source == null))
			{
				source = runLogLine.Source;
				ClearSelection();
			}
		}
	}

	private void DrawEmpty()
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = 10f * globalScale;
		float wrapWidth = MathF.Max(1f, x - num * 2f);
		float num2 = cursorScreenPos.Y + num;
		if (bufferedCount > 0)
		{
			string text = Loc.T(L.Log.NoMatches);
			TextDraw.Wrapped(text, new Vector2(cursorScreenPos.X + num, num2), wrapWidth, Styling.TextDim);
			num2 += TextDraw.MeasureWrapped(text, wrapWidth).Y + num;
			ImGui.SetCursorScreenPos(new Vector2(cursorScreenPos.X + num, num2));
			if (PillButton.Draw("##atm_log_reset_empty", Loc.T(L.Log.ResetFilters), Styling.AccentGlow, PillButton.Emphasis.Tinted, FontAwesomeIcon.Undo, enabled: true, 30f))
			{
				ResetFilters();
			}
		}
		else
		{
			string text2 = Loc.T(L.Log.Empty);
			TextDraw.Wrapped(text2, new Vector2(cursorScreenPos.X + num, num2), wrapWidth, Styling.TextDim);
			num2 += TextDraw.MeasureWrapped(text2, wrapWidth).Y + num * 0.6f;
			string text3 = Loc.T(L.Log.Footer, "[ATM]");
			TextDraw.Wrapped(text3, new Vector2(cursorScreenPos.X + num, num2), wrapWidth, Styling.TextMuted);
			num2 += TextDraw.MeasureWrapped(text3, wrapWidth).Y;
			ImGui.Dummy(new Vector2(x, num2 - cursorScreenPos.Y));
		}
	}

	private bool IsSelected(long sequence)
	{
		if (HasSelection && sequence >= Math.Min(anchorSequence, focusSequence))
		{
			return sequence <= Math.Max(anchorSequence, focusSequence);
		}
		return false;
	}

	private void ClearSelection()
	{
		anchorSequence = 0L;
		focusSequence = 0L;
	}

	private void SelectSingle(int index)
	{
		anchorSequence = view[index].Sequence;
		focusSequence = anchorSequence;
	}

	private void ClickRow(int index, bool extend)
	{
		long sequence = view[index].Sequence;
		if (extend && HasSelection)
		{
			focusSequence = sequence;
		}
		else if (anchorSequence == sequence && focusSequence == sequence)
		{
			ClearSelection();
		}
		else
		{
			SelectSingle(index);
		}
	}

	private void SelectAll()
	{
		if (viewCount != 0)
		{
			anchorSequence = view[0].Sequence;
			focusSequence = view[viewCount - 1].Sequence;
		}
	}

	private void MoveSelection(int delta, bool extend)
	{
		if (viewCount != 0)
		{
			int num = (HasSelection ? Math.Clamp(LowerBound(focusSequence) + delta, 0, viewCount - 1) : ((delta < 0) ? (viewCount - 1) : 0));
			if (extend && HasSelection)
			{
				focusSequence = view[num].Sequence;
			}
			else
			{
				SelectSingle(num);
			}
			pendingScrollIndex = num;
			if (num < viewCount - 1 && follow)
			{
				Detach();
			}
		}
	}

	private (int Low, int High) SelectionIndices()
	{
		if (!HasSelection)
		{
			return (Low: 0, High: -1);
		}
		int item = LowerBound(Math.Min(anchorSequence, focusSequence));
		int item2 = LowerBound(Math.Max(anchorSequence, focusSequence) + 1) - 1;
		return (Low: item, High: item2);
	}

	private int LowerBound(long sequence)
	{
		int num = 0;
		int num2 = viewCount;
		while (num < num2)
		{
			int num3 = num + num2 >> 1;
			if (view[num3].Sequence < sequence)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		return num;
	}

	private int SingleSelectionIndex()
	{
		if (!HasSelection || anchorSequence != focusSequence)
		{
			return -1;
		}
		int num = LowerBound(anchorSequence);
		if (num >= viewCount || view[num].Sequence != anchorSequence)
		{
			return -1;
		}
		return num;
	}

	private void OnViewRebuilt(long previousTail, bool filterChanged)
	{
		if (filterChanged)
		{
			sourceColumn = 0f;
		}
		if (HasSelection)
		{
			(int Low, int High) tuple = SelectionIndices();
			var (num, _) = tuple;
			if (tuple.High < num)
			{
				ClearSelection();
			}
		}
		if (!follow && viewCount != 0 && view[viewCount - 1].Sequence != previousTail)
		{
			int num2 = 0;
			int num3 = viewCount - 1;
			while (num3 >= 0 && view[num3].Sequence > detachedTail)
			{
				num2++;
				num3--;
			}
			newWhileDetached = num2;
		}
	}

	private void HandleShortcuts()
	{
		if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
		{
			return;
		}
		ImGuiIOPtr iO = ImGui.GetIO();
		if (iO.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.F))
		{
			focusSearch = true;
		}
		else
		{
			if (iO.WantTextInput || searchFocused)
			{
				return;
			}
			if (iO.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.C))
			{
				if (HasSelection)
				{
					var (low, high) = SelectionIndices();
					CopyRange(low, high);
				}
				else
				{
					CopyView();
				}
			}
			else if (iO.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.A))
			{
				SelectAll();
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
			{
				MoveSelection(-1, iO.KeyShift);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
			{
				MoveSelection(1, iO.KeyShift);
			}
		}
	}

	private void CopyView()
	{
		if (viewCount != 0)
		{
			ImGui.SetClipboardText(RunLogReport.WithHeader(view.AsSpan(0, viewCount), in builtFilter, bufferedCount));
			copiedAtMs = Environment.TickCount64;
			ShowNotice(Loc.Plural(L.Log.CopiedLines, viewCount));
		}
	}

	private void CopyRange(int low, int high)
	{
		if (low >= 0 && high >= low && high < viewCount)
		{
			int num = high - low + 1;
			ImGui.SetClipboardText(RunLogReport.Plain(view.AsSpan(low, num)));
			ShowNotice(Loc.Plural(L.Log.CopiedLines, num));
		}
	}
}
