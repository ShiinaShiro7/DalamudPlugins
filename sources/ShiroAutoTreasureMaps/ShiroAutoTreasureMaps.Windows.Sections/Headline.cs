using System;
using System.Collections.Generic;
using System.Numerics;
using ShiroAutoTreasureMaps.Core.Localization;
using ShiroAutoTreasureMaps.Core.Stats;
using ShiroAutoTreasureMaps.Core.Tasks;
using ShiroAutoTreasureMaps.Windows.Components;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace ShiroAutoTreasureMaps.Windows.Sections;

internal static class Headline
{
	private const float GreetingGap = 8f;

	private const float DetailGap = 6f;

	private const float RightGap = 18f;

	private const float PluginsButtonHeight = 30f;

	public static bool Draw(TreasureController controller, RunHistory history)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		ReadyState.Info info = ReadyState.Resolve(controller);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = ImGui.GetContentRegionAvail().X;
		float num = cursorScreenPos.Y;
		var (icon, color, text) = Greeting();
		using (Fonts.PushCaption())
		{
			Vector2 vector = TextDraw.Measure(text);
			Vector2 vector2 = TextDraw.IconSize(icon);
			TextDraw.Icon(icon, new Vector2(cursorScreenPos.X + 1f * globalScale, num + (vector.Y - vector2.Y) * 0.5f), color);
			TextDraw.At(text, new Vector2(cursorScreenPos.X + vector2.X + 8f * globalScale, num), Styling.TextDim);
			num += vector.Y + 8f * globalScale;
		}
		float textLineHeight;
		using (Fonts.PushTitle())
		{
			textLineHeight = ImGui.GetTextLineHeight();
		}
		float textLineHeight2 = ImGui.GetTextLineHeight();
		float num2 = textLineHeight + 6f * globalScale + textLineHeight2;
		float midY = num + num2 * 0.5f;
		float num3 = DrawRightColumn(info, history, cursorScreenPos.X + x, midY, out var openPlugins);
		float maxWidth = x - num3 - 18f * globalScale;
		using (Fonts.PushTitle())
		{
			TextDraw.At(TextDraw.Truncate(info.Title + Loc.T(L.Treasure.SentenceEnd), maxWidth), new Vector2(cursorScreenPos.X, num), Styling.TextStrong);
		}
		num += textLineHeight + 6f * globalScale;
		TextDraw.At(TextDraw.Truncate(info.Detail, maxWidth), new Vector2(cursorScreenPos.X, num), Styling.TextDim);
		num += textLineHeight2;
		ImGui.SetCursorScreenPos(cursorScreenPos);
		ImGui.Dummy(new Vector2(x, num - cursorScreenPos.Y));
		return openPlugins;
	}

	private static (FontAwesomeIcon Icon, Vector4 Color, string Greeting) Greeting()
	{
		switch (DateTime.Now.Hour)
		{
		case 5:
		case 6:
		case 7:
		case 8:
		case 9:
		case 10:
		case 11:
			return (Icon: FontAwesomeIcon.Sun, Color: Styling.AccentAmber, Greeting: Loc.T(L.Shell.GreetingMorning));
		case 12:
		case 13:
		case 14:
		case 15:
		case 16:
			return (Icon: FontAwesomeIcon.Sun, Color: Styling.AccentAmber, Greeting: Loc.T(L.Shell.GreetingAfternoon));
		case 17:
		case 18:
		case 19:
		case 20:
		case 21:
			return (Icon: FontAwesomeIcon.CloudMoon, Color: Styling.AccentGlowSoft, Greeting: Loc.T(L.Shell.GreetingEvening));
		default:
			return (Icon: FontAwesomeIcon.Moon, Color: Styling.AccentBlue, Greeting: Loc.T(L.Shell.GreetingNight));
		}
	}

	private static float DrawRightColumn(ReadyState.Info info, RunHistory history, float rightX, float midY, out bool openPlugins)
	{
		float globalScale = ImGuiHelpers.GlobalScale;
		openPlugins = false;
		if (info.Kind == ReadyState.Kind.SetupNeeded)
		{
			string label = Loc.T(L.Treasure.OpenPlugins);
			float num = PillButton.Width(label, FontAwesomeIcon.Plug);
			ImGui.SetCursorScreenPos(new Vector2(rightX - num, midY - 30f * globalScale * 0.5f));
			openPlugins = PillButton.Draw("##atm_open_plugins", label, Styling.AccentRose, PillButton.Emphasis.Tinted, FontAwesomeIcon.Plug, enabled: true, 30f);
			return num;
		}
		var (text, text2) = LastRun(history);
		using (Fonts.PushCaption())
		{
			Vector2 vector = TextDraw.Measure(text);
			Vector2 vector2 = TextDraw.Measure(text2);
			float num2 = 3f * globalScale;
			float num3 = midY - (vector.Y + num2 + vector2.Y) * 0.5f;
			TextDraw.At(text, new Vector2(rightX - vector.X, num3), Styling.TextSecondary);
			TextDraw.At(text2, new Vector2(rightX - vector2.X, num3 + vector.Y + num2), Styling.TextDim);
			return MathF.Max(vector.X, vector2.X);
		}
	}

	private static (string Title, string Detail) LastRun(RunHistory history)
	{
		List<RunRecord> records = history.Records;
		if (records.Count == 0)
		{
			return (Title: Loc.T(L.Treasure.NoRunsYet), Detail: Loc.T(L.Treasure.StatsAppearHere));
		}
		RunRecord runRecord = records[0];
		return (Title: Loc.T(L.Treasure.LastRun, runRecord.MapsCompleted), Detail: Formatting.Elapsed(runRecord.Duration));
	}
}
