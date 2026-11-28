using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Market;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Core.Treasure;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class RunningPanel
{
	private const float PadX = 18f;

	private const int TileCount = 4;

	private static uint cachedTerritoryId = uint.MaxValue;

	private static string cachedZoneName = string.Empty;

	private static CachedText mapsDoneText;

	private static CachedText mapsOfLimitText;

	private static CachedText failedText;

	private static CachedText gilText;

	private static CachedText itemsText;

	private static CachedText timeLeftText;

	private static readonly MapTallyCards tallyCards = new MapTallyCards();

	public static void Draw(TreasureController controller)
	{
		bool paused = controller.Paused;
		var (accent, accentSoft, label) = PhasePalette(controller);
		DrawHeaderStrip(CurrentZoneName(), accent, accentSoft, paused);
		Styling.VSpace(6f);
		DrawHeroCard(controller, accent, accentSoft, label);
		Styling.VSpace(10f);
		DrawStatTiles(controller);
	}

	public static void DrawTallies(TreasureController controller)
	{
		TreasureSession sessionSnapshot = controller.SessionSnapshot;
		if (sessionSnapshot != null)
		{
			Dictionary<uint, MapTally> tallies = sessionSnapshot.Tallies;
			if (tallies != null && tallies.Count > 0)
			{
				Styling.VSpace(20f);
				tallyCards.Draw(sessionSnapshot.Tallies, sessionSnapshot.TallyRevision);
			}
		}
	}

	private static void DrawHeaderStrip(string footer, Vector4 accent, Vector4 accentSoft, bool paused)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float textLineHeight = ImGui.GetTextLineHeight();
		float num = cursorScreenPos.Y + textLineHeight * 0.5f;
		Vector4 color = (paused ? accent : Styling.PulseColor(accent, accentSoft));
		float num2 = 4f * globalScale;
		Paint.Dot(windowDrawList, new Vector2(cursorScreenPos.X + num2 + 3f * globalScale, num), num2, color);
		string label = (paused ? Loc.T(L.Shell.StatusPaused) : Loc.T(L.Shell.StatusRunning));
		Vector2 vector = TextDraw.SmallCapsSize(label);
		TextDraw.SmallCaps(label, new Vector2(cursorScreenPos.X + num2 * 2f + 12f * globalScale, num - vector.Y * 0.5f), Styling.TextSecondary);
		using (Fonts.PushCaption())
		{
			Vector2 vector2 = TextDraw.Measure(footer);
			TextDraw.At(footer, new Vector2(cursorScreenPos.X + x - vector2.X, num - vector2.Y * 0.5f), Styling.TextMuted);
		}
		ImGui.Dummy(new Vector2(x, textLineHeight));
	}

	private static void DrawHeroCard(TreasureController controller, Vector4 accent, Vector4 accentSoft, string label)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		Vector2 vector = new Vector2(ImGui.GetContentRegionAvail().X, 142f * globalScale);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 max = cursorScreenPos + vector;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		bool flag = controller.Running && !controller.Paused;
		float rounding = 12f * globalScale;
		Paint.Card(windowDrawList, cursorScreenPos, max, rounding, accent, flag ? 0.1f : 0.03f, 0f, elevated: true);
		if (flag)
		{
			Paint.Stroke(windowDrawList, cursorScreenPos, max, Styling.PulseColor(Styling.WithAlpha(accent, 0.5f), accentSoft), rounding, 1.6f);
		}
		float num = 18f * globalScale;
		float num2 = vector.Y * 0.5f - 18f * globalScale;
		Vector2 center = new Vector2(cursorScreenPos.X + num + num2, cursorScreenPos.Y + vector.Y * 0.5f);
		DrawRunRing(center, num2, accent, flag);
		float num3 = center.X + num2 + 20f * globalScale;
		float num4 = max.X - num - num3;
		float num5 = cursorScreenPos.Y + 16f * globalScale;
		Vector2 vector2 = DrawPhaseChip(num3, num5, label, accent, accentSoft);
		if (controller.StopAfterMap && controller.CanStopAfterMap)
		{
			DrawPhaseChip(num3 + vector2.X + 6f * globalScale, num5, Loc.T(L.Run.StopAfterMapChip), Styling.AccentMint, Styling.AccentMintSoft);
		}
		num5 += vector2.Y + 10f * globalScale;
		num5 = DrawStatus(controller.Status, num3, num4, num5);
		float num6 = 8f * globalScale;
		Vector2 origin = new Vector2(num3, num5);
		if (flag)
		{
			Paint.IndeterminateBar(windowDrawList, origin, num4, num6, accent);
		}
		else
		{
			Paint.Bar(windowDrawList, origin, num4, num6, 0f, accent);
		}
		num5 += num6 + 8f * globalScale;
		using (Fonts.PushCaption())
		{
			string text = MapsDone(controller);
			TextDraw.At(text, new Vector2(num3, num5), Styling.WithAlpha(accentSoft, 0.9f));
			DrawMapDetail(controller.Progress, num3 + TextDraw.Measure(text).X, num3 + num4, num5, accentSoft);
		}
		ImGui.Dummy(vector);
	}

	private static float DrawStatus(string status, float x, float width, float y)
	{
		TextDraw.At(TextDraw.Truncate(string.IsNullOrWhiteSpace(status) ? Loc.T(L.Common.Working) : status, width), new Vector2(x, y), Styling.TextSecondary);
		return y + ImGui.GetTextLineHeight() + 12f * ImGuiHelpers.GlobalScale;
	}

	private static void DrawRunRing(Vector2 center, float radius, Vector4 accent, bool active)
	{
		float thickness = 6f * ImGuiHelpers.GlobalScale;
		ProgressRing.Track(center, radius, thickness, Styling.WithAlpha(Styling.BorderDim, 0.7f));
		if (active)
		{
			ProgressRing.Sweep(center, radius, thickness, accent, 3400.0, 1.8849558f, 1f);
		}
		ProgressRing.CenterIcon(center, FontAwesomeIcon.Map, Styling.TextDim, radius * 0.55f);
	}

	private static void DrawMapDetail(TreasureProgress progress, float x, float right, float y, Vector4 accentSoft)
	{
		if (progress.HasMap)
		{
			Vector4 color = Styling.WithAlpha(accentSoft, 0.9f);
			string text = MapRunText.Fight(progress);
			if (text.Length > 0)
			{
				TextDraw.Trailing(text, x, right, y, color);
				x += TextDraw.Measure("  ·  ").X + TextDraw.Measure(text).X;
			}
			if (MapRunText.HasHuntTime(progress) && x < right)
			{
				TextDraw.Trailing(MapRunText.HuntTime(progress), x, right, y, color);
			}
		}
	}

	private static string MapsDone(TreasureController controller)
	{
		int num = controller.SessionSnapshot?.MapsRun ?? 0;
		int runMapLimit = Plugin.Instance.Configuration.RunMapLimit;
		if (runMapLimit <= 0)
		{
			return mapsDoneText.Get(num, (long key) => Loc.Plural(L.Run.MapsDone, (int)key));
		}
		return mapsOfLimitText.Get(((long)runMapLimit << 32) | (uint)num, (long key) => Loc.T(L.Run.MapsOfLimit, (int)(key & 0xFFFFFFFFu), (int)(key >> 32)));
	}

	private static Vector2 DrawPhaseChip(float x, float y, string text, Vector4 accent, Vector4 accentSoft)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		float num = 9f * globalScale;
		float num2 = 3f * globalScale;
		using (Fonts.PushCaption())
		{
			string text2 = TextDraw.Upper(text);
			Vector2 vector = TextDraw.Measure(text2);
			Vector2 vector2 = new Vector2(x, y);
			Vector2 vector3 = vector2 + new Vector2(num * 2f + vector.X, vector.Y + num2 * 2f);
			Paint.Pill(windowDrawList, vector2, vector3, Styling.WithAlpha(accent, 0.28f), Styling.WithAlpha(accent, 0.65f));
			TextDraw.At(text2, new Vector2(x + num, y + num2), accentSoft);
			return vector3 - vector2;
		}
	}

	private static (Vector4 Accent, Vector4 AccentSoft, string Label) PhasePalette(TreasureController controller)
	{
		if (!controller.Running)
		{
			return (Accent: Styling.TextDim, AccentSoft: Styling.TextSecondary, Label: Loc.T(L.Run.PhaseReady));
		}
		if (controller.Paused)
		{
			if (controller.PauseReason != PauseReason.InContent)
			{
				return (Accent: Styling.AccentAmber, AccentSoft: Styling.AccentAmberSoft, Label: Loc.T(L.Run.PhasePaused));
			}
			return (Accent: Styling.AccentAmber, AccentSoft: Styling.AccentAmberSoft, Label: Loc.T(L.Run.PhasePausedInContent));
		}
		return controller.Phase switch
		{
			TreasurePhase.Fighting => (Accent: Styling.AccentGlow, AccentSoft: Styling.AccentGlowSoft, Label: Loc.T(L.Run.PhaseFighting)), 
			TreasurePhase.Finishing => (Accent: Styling.AccentMint, AccentSoft: Styling.AccentMintSoft, Label: Loc.T(L.Run.PhaseFinishing)), 
			TreasurePhase.Idle => (Accent: Styling.TextDim, AccentSoft: Styling.TextSecondary, Label: Loc.T(L.Run.PhaseStandingBy)), 
			_ => (Accent: Styling.AccentBlue, AccentSoft: Styling.AccentBlueSoft, Label: ReadyState.PhaseLabel(controller.Phase)), 
		};
	}

	private static void DrawStatTiles(TreasureController controller)
	{
		TreasureSession sessionSnapshot = controller.SessionSnapshot;
		float globalScale = ImGuiHelpers.GlobalScale;
		float num = 8f * globalScale;
		float width = (ImGui.GetContentRegionAvail().X - num * 3f) / 4f;
		int num2 = sessionSnapshot?.MapsFailed ?? 0;
		string detail = ((num2 > 0) ? failedText.Get(num2, (long key) => Loc.Plural(L.Run.Failed, (int)key)) : null);
		MetricTile.Draw(Loc.T(L.Run.TileLooted), NumberText.Of(sessionSnapshot?.MapsCompleted ?? 0), detail, Styling.AccentGlow, width);
		if (sessionSnapshot != null && ImGui.IsItemHovered())
		{
			Tooltip.Show(MapsTooltip(sessionSnapshot));
		}
		ImGui.SameLine(0f, num);
		int num3 = sessionSnapshot?.ItemsGained ?? 0;
		int num4 = sessionSnapshot?.Tomestones ?? 0;
		string detail2 = ((num3 > 0 || num4 > 0) ? itemsText.Get(((long)num3 << 32) | (uint)num4, (long key) => LootLine((int)(key >> 32), (int)(key & 0xFFFFFFFFu))) : null);
		long num5 = ((sessionSnapshot == null) ? 0 : LootPrices.ValueOf(sessionSnapshot.Tallies));
		int num6 = ((sessionSnapshot != null) ? (sessionSnapshot.Gil - sessionSnapshot.GilSpentOnMaps) : 0);
		string value = gilText.Get(num6, (long key) => key.ToString("N0", Loc.Culture));
		MetricTile.Draw(Loc.T(L.Run.TileGil), value, detail2, Styling.AccentAmber, width);
		if (sessionSnapshot != null && (sessionSnapshot.NotableItems.Count > 0 || sessionSnapshot.MapsBought > 0 || num5 > 0) && ImGui.IsItemHovered())
		{
			Tooltip.Show(GilTooltip(sessionSnapshot, num5));
		}
		ImGui.SameLine(0f, num);
		MetricTile.Draw(Loc.T(L.Run.TilePortals), NumberText.Of(sessionSnapshot?.PortalsSeen ?? 0), null, Styling.AccentNebula, width);
		ImGui.SameLine(0f, num);
		TimeSpan timeSpan = sessionSnapshot?.Elapsed ?? TimeSpan.Zero;
		MetricTile.Draw(Loc.T(L.Run.TileElapsed), Formatting.Elapsed(timeSpan), TimeLeft(timeSpan), Styling.AccentBlue, width);
	}

	private static string LootLine(int items, int tomestones)
	{
		if (tomestones == 0)
		{
			return Loc.Plural(L.MapRun.Items, items);
		}
		string text = Loc.Plural(L.MapRun.Tomestones, tomestones);
		if (items != 0)
		{
			return Loc.Plural(L.MapRun.Items, items) + "  ·  " + text;
		}
		return text;
	}

	private static string? TimeLeft(TimeSpan elapsed)
	{
		int runMinuteLimit = Plugin.Instance.Configuration.RunMinuteLimit;
		if (runMinuteLimit <= 0)
		{
			return null;
		}
		int num = Math.Max(0, (int)Math.Ceiling((double)runMinuteLimit - elapsed.TotalMinutes));
		return timeLeftText.Get(num, (long key) => Loc.T(L.Run.MinutesLeft, (int)key));
	}

	private static string MapsTooltip(TreasureSession session)
	{
		StringBuilder stringBuilder = new StringBuilder(Loc.T(L.Run.TooltipMapsRun, session.MapsRun));
		AppendCount(stringBuilder, MapOutcome.TimedOut, session.MapsTimedOut);
		AppendCount(stringBuilder, MapOutcome.Died, session.MapsKnockedOut);
		AppendCount(stringBuilder, MapOutcome.DigFailed, session.MapsDigFailed);
		AppendCount(stringBuilder, MapOutcome.Unreachable, session.MapsUnreachable);
		AppendCount(stringBuilder, MapOutcome.Faulted, session.MapsFaulted);
		if (session.MapsGathered > 0)
		{
			stringBuilder.Append('\n').Append(Loc.T(L.Run.TooltipCount, Loc.T(L.Gather.MapsGathered), session.MapsGathered));
		}
		return stringBuilder.ToString();
	}

	private static void AppendCount(StringBuilder lines, MapOutcome outcome, int count)
	{
		if (count > 0)
		{
			lines.Append('\n').Append(Loc.T(L.Run.TooltipCount, Loc.T(MapOutcomes.Label(outcome)), count));
		}
	}

	private static string GilTooltip(TreasureSession session, long lootValue)
	{
		StringBuilder stringBuilder = new StringBuilder();
		int value;
		if (session.MapsBought > 0 || lootValue > 0)
		{
			LocString tooltipCount = L.Run.TooltipCount;
			string arg = Loc.T(L.Market.TooltipLooted);
			value = session.Gil;
			stringBuilder.Append(Loc.T(tooltipCount, arg, value.ToString("N0", Loc.Culture)));
		}
		if (lootValue > 0)
		{
			stringBuilder.Append('\n').Append(Loc.T(L.Run.TooltipCount, Loc.T(L.Stats.LootValue), lootValue.ToString("N0", Loc.Culture)));
		}
		if (session.MapsBought > 0)
		{
			StringBuilder stringBuilder2 = stringBuilder.Append('\n');
			LocString tooltipCount2 = L.Run.TooltipCount;
			string arg2 = Loc.T(L.Market.TooltipSpent);
			value = session.GilSpentOnMaps;
			stringBuilder2.Append(Loc.T(tooltipCount2, arg2, value.ToString("N0", Loc.Culture)));
			stringBuilder.Append('\n').Append(Loc.T(L.Run.TooltipCount, Loc.T(L.Market.TooltipBought), session.MapsBought));
		}
		if (session.NotableItems.Count == 0)
		{
			return stringBuilder.ToString();
		}
		if (stringBuilder.Length > 0)
		{
			stringBuilder.Append('\n');
		}
		stringBuilder.Append(Loc.T(L.Run.TooltipNotable));
		foreach (KeyValuePair<uint, int> notableItem in session.NotableItems)
		{
			notableItem.Deconstruct(out var key, out value);
			uint itemId = key;
			int arg3 = value;
			stringBuilder.Append('\n').Append(Loc.T(L.Run.TooltipItem, NotableLoot.Name(itemId), arg3));
		}
		return stringBuilder.ToString();
	}

	private static string CurrentZoneName()
	{
		uint territoryType = Svc.ClientState.TerritoryType;
		if (territoryType == cachedTerritoryId)
		{
			return cachedZoneName;
		}
		cachedTerritoryId = territoryType;
		cachedZoneName = GameGlyphs.Cover(Svc.Data.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryType)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty);
		if (cachedZoneName.Length == 0)
		{
			cachedZoneName = Loc.T(L.Run.SomewhereElse);
		}
		return cachedZoneName;
	}
}
